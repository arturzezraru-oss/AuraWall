using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace AuraWall
{
    public class AudioData
    {
        public float[] Bands; // 32 bands [0..1]
        public float Bass;
        public float Mid;
        public float Treble;
        public float Peak;

        public AudioData()
        {
            Bands = new float[32];
        }
    }

    public class AudioLoopback : IDisposable
    {
        private const int AUDCLNT_SHAREMODE_SHARED = 0;
        private const int AUDCLNT_STREAMFLAGS_LOOPBACK = 0x00020000;
        private const int CLSCTX_ALL = 0x17;
        private const int FftSize = 512;

        private Thread _thread;
        private volatile bool _running;
        private readonly object _lock = new object();
        private AudioData _latest = new AudioData();

        private float[] _ringBuffer = new float[FftSize];
        private int _ringPos = 0;
        private float[] _smoothBands = new float[32];

        public bool IsActive { get; private set; }
        public string LastError { get; private set; }

        public void Start()
        {
            if (_running) return;
            _running = true;
            _thread = new Thread(CaptureLoop);
            _thread.IsBackground = true;
            _thread.SetApartmentState(ApartmentState.MTA);
            _thread.Start();
        }

        public void Stop()
        {
            _running = false;
            if (_thread != null && _thread.IsAlive)
            {
                _thread.Join(500);
            }
            IsActive = false;
        }

        public AudioData GetLatest()
        {
            lock (_lock)
            {
                AudioData copy = new AudioData();
                Array.Copy(_latest.Bands, copy.Bands, 32);
                copy.Bass = _latest.Bass;
                copy.Mid = _latest.Mid;
                copy.Treble = _latest.Treble;
                copy.Peak = _latest.Peak;
                return copy;
            }
        }

        private void CaptureLoop()
        {
            while (_running)
            {
                RunCaptureSession();
                if (_running)
                {
                    // Auto-reconnect after audio device switch/unplug
                    for (int i = 0; i < 20 && _running; i++) Thread.Sleep(100);
                }
            }
        }

        private void RunCaptureSession()
        {
            IMMDeviceEnumerator enumerator = null;
            IMMDevice device = null;
            IAudioClient audioClient = null;
            IAudioCaptureClient captureClient = null;
            try
            {
                Guid clsidEnumerator = new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E");
                Type enumType = Type.GetTypeFromCLSID(clsidEnumerator);
                enumerator = (IMMDeviceEnumerator)Activator.CreateInstance(enumType);

                int hr = enumerator.GetDefaultAudioEndpoint(0 /* eRender */, 1 /* eMultimedia */, out device);
                if (hr != 0 || device == null)
                {
                    LastError = "No default audio render device found";
                    return;
                }

                Guid iidAudioClient = new Guid("1CB9AD4C-DBFA-4C32-B178-C2F568A703B2");
                object clientObj;
                hr = device.Activate(ref iidAudioClient, CLSCTX_ALL, IntPtr.Zero, out clientObj);
                if (hr != 0 || clientObj == null)
                {
                    LastError = "Failed to activate IAudioClient";
                    return;
                }

                audioClient = (IAudioClient)clientObj;
                IntPtr formatPtr;
                hr = audioClient.GetMixFormat(out formatPtr);
                if (hr != 0 || formatPtr == IntPtr.Zero)
                {
                    LastError = "Failed to get mix format";
                    return;
                }

                WAVEFORMATEX wfx = (WAVEFORMATEX)Marshal.PtrToStructure(formatPtr, typeof(WAVEFORMATEX));
                int channels = wfx.nChannels;
                int bitsPerSample = wfx.wBitsPerSample;
                int blockAlign = wfx.nBlockAlign;
                bool isFloat = (wfx.wFormatTag == 3) || (wfx.wFormatTag == 0xFFFE && bitsPerSample == 32);

                if (channels <= 0 || blockAlign <= 0)
                {
                    Marshal.FreeCoTaskMem(formatPtr);
                    LastError = "Invalid audio format";
                    return;
                }

                long hnsRequestedDuration = 1000000;
                hr = audioClient.Initialize(
                    AUDCLNT_SHAREMODE_SHARED,
                    AUDCLNT_STREAMFLAGS_LOOPBACK,
                    hnsRequestedDuration,
                    0,
                    formatPtr,
                    IntPtr.Zero);

                Marshal.FreeCoTaskMem(formatPtr);

                if (hr != 0)
                {
                    LastError = "IAudioClient.Initialize failed: 0x" + hr.ToString("X");
                    return;
                }

                Guid iidCaptureClient = new Guid("C8ADBD64-E71E-48A0-A4DE-185C395CD317");
                object captureObj;
                hr = audioClient.GetService(ref iidCaptureClient, out captureObj);
                if (hr != 0 || captureObj == null)
                {
                    LastError = "Failed to get IAudioCaptureClient";
                    return;
                }

                captureClient = (IAudioCaptureClient)captureObj;
                hr = audioClient.Start();
                if (hr != 0)
                {
                    LastError = "IAudioClient.Start failed";
                    return;
                }

                IsActive = true;

                while (_running)
                {
                    Thread.Sleep(16);

                    uint packetLength = 0;
                    hr = captureClient.GetNextPacketSize(out packetLength);
                    if (hr != 0) break; // Device invalidated -> trigger auto-reconnect
                    bool hadSamples = false;

                    while (packetLength > 0 && _running)
                    {
                        IntPtr dataPtr;
                        uint numFrames;
                        uint flags;
                        ulong devPos;
                        ulong qpcPos;

                        hr = captureClient.GetBuffer(out dataPtr, out numFrames, out flags, out devPos, out qpcPos);
                        if (hr != 0) break;

                        bool silent = (flags & 0x2) != 0;
                        if (!silent && dataPtr != IntPtr.Zero && numFrames > 0)
                        {
                            ProcessSamplesSafe(dataPtr, (int)numFrames, channels, bitsPerSample, blockAlign, isFloat);
                            hadSamples = true;
                        }
                        else if (silent && numFrames > 0)
                        {
                            int count = Math.Min((int)numFrames, FftSize);
                            for (int i = 0; i < count; i++)
                            {
                                _ringBuffer[_ringPos] = 0f;
                                _ringPos = (_ringPos + 1) % FftSize;
                            }
                            hadSamples = true;
                        }

                        captureClient.ReleaseBuffer(numFrames);
                        hr = captureClient.GetNextPacketSize(out packetLength);
                        if (hr != 0) break;
                    }

                    if (hr != 0) break;
                    if (hadSamples) ComputeSpectrum();
                    else DecaySpectrum();
                }
            }
            catch (Exception ex)
            {
                LastError = ex.Message;
            }
            finally
            {
                IsActive = false;
                if (audioClient != null) { try { audioClient.Stop(); } catch { } }
                if (captureClient != null) { try { Marshal.ReleaseComObject(captureClient); } catch { } }
                if (audioClient != null) { try { Marshal.ReleaseComObject(audioClient); } catch { } }
                if (device != null) { try { Marshal.ReleaseComObject(device); } catch { } }
                if (enumerator != null) { try { Marshal.ReleaseComObject(enumerator); } catch { } }
            }
        }

        private byte[] _managedBuf = new byte[65536];

        private void ProcessSamplesSafe(IntPtr dataPtr, int frames, int channels, int bitsPerSample, int stride, bool isFloat)
        {
            if (frames <= 0 || channels <= 0 || stride <= 0) return;
            int totalBytes = frames * stride;
            if (totalBytes <= 0 || totalBytes > 1048576) return;
            if (_managedBuf.Length < totalBytes) _managedBuf = new byte[totalBytes];

            Marshal.Copy(dataPtr, _managedBuf, 0, totalBytes);

            int bytesPerSample = bitsPerSample / 8;
            if (bytesPerSample <= 0) return;

            for (int i = 0; i < frames; i++)
            {
                int frameOffset = i * stride;
                float mono = 0f;
                if (isFloat && bitsPerSample == 32)
                {
                    for (int c = 0; c < channels; c++)
                    {
                        int off = frameOffset + c * 4;
                        if (off + 4 <= totalBytes) mono += BitConverter.ToSingle(_managedBuf, off);
                    }
                    mono /= channels;
                }
                else if (bitsPerSample == 16)
                {
                    for (int c = 0; c < channels; c++)
                    {
                        int off = frameOffset + c * 2;
                        if (off + 2 <= totalBytes) mono += BitConverter.ToInt16(_managedBuf, off) / 32768f;
                    }
                    mono /= channels;
                }

                if (float.IsNaN(mono) || float.IsInfinity(mono)) mono = 0f;
                _ringBuffer[_ringPos] = mono;
                _ringPos = (_ringPos + 1) % FftSize;
            }
        }

        private void DecaySpectrum()
        {
            lock (_lock)
            {
                float peak = 0f;
                for (int i = 0; i < 32; i++)
                {
                    _smoothBands[i] *= 0.85f;
                    if (_smoothBands[i] < 0.001f) _smoothBands[i] = 0f;
                    _latest.Bands[i] = _smoothBands[i];
                    if (_smoothBands[i] > peak) peak = _smoothBands[i];
                }
                _latest.Bass *= 0.85f;
                _latest.Mid *= 0.85f;
                _latest.Treble *= 0.85f;
                _latest.Peak = peak;
            }
        }

        private void ComputeSpectrum()
        {
            double[] real = new double[FftSize];
            double[] imag = new double[FftSize];

            // Apply Hann window from ring buffer
            for (int i = 0; i < FftSize; i++)
            {
                int idx = (_ringPos + i) % FftSize;
                double hann = 0.5 * (1.0 - Math.Cos(2.0 * Math.PI * i / (FftSize - 1)));
                real[i] = _ringBuffer[idx] * hann;
                imag[i] = 0.0;
            }

            // Iterative Cooley-Tukey FFT
            int n = FftSize;
            int j = 0;
            for (int i = 0; i < n; i++)
            {
                if (i < j)
                {
                    double tr = real[i]; real[i] = real[j]; real[j] = tr;
                    double ti = imag[i]; imag[i] = imag[j]; imag[j] = ti;
                }
                int m = n >> 1;
                while (m >= 1 && j >= m)
                {
                    j -= m;
                    m >>= 1;
                }
                j += m;
            }

            for (int s = 1; s < n; s <<= 1)
            {
                double angle = -Math.PI / s;
                double wStepR = Math.Cos(angle);
                double wStepI = Math.Sin(angle);
                for (int k = 0; k < n; k += (s << 1))
                {
                    double wR = 1.0;
                    double wI = 0.0;
                    for (int m = 0; m < s; m++)
                    {
                        int even = k + m;
                        int odd = even + s;
                        double tR = wR * real[odd] - wI * imag[odd];
                        double tI = wR * imag[odd] + wI * real[odd];
                        real[odd] = real[even] - tR;
                        imag[odd] = imag[even] - tI;
                        real[even] += tR;
                        imag[even] += tI;
                        double nextWR = wR * wStepR - wI * wStepI;
                        wI = wR * wStepI + wI * wStepR;
                        wR = nextWR;
                    }
                }
            }

            // Map 256 bins into 32 logarithmic bands
            int half = FftSize / 2;
            float[] rawBands = new float[32];
            for (int b = 0; b < 32; b++)
            {
                int startBin = (int)Math.Floor(Math.Pow(half, (double)b / 32.0));
                int endBin = (int)Math.Floor(Math.Pow(half, (double)(b + 1) / 32.0));
                if (startBin < 1) startBin = 1;
                if (endBin <= startBin) endBin = startBin + 1;
                if (endBin > half) endBin = half;

                double sum = 0.0;
                for (int bin = startBin; bin < endBin; bin++)
                {
                    double mag = Math.Sqrt(real[bin] * real[bin] + imag[bin] * imag[bin]) / (FftSize * 0.25);
                    sum += mag;
                }
                double avg = sum / (endBin - startBin);
                // Logarithmic compression for visual balance
                float val = (float)Math.Min(1.0, Math.Pow(avg * 2.4, 0.65));
                rawBands[b] = val;
            }

            lock (_lock)
            {
                float bass = 0f, mid = 0f, treble = 0f, peak = 0f;
                for (int i = 0; i < 32; i++)
                {
                    // Fast attack, smooth release
                    if (rawBands[i] > _smoothBands[i])
                        _smoothBands[i] = _smoothBands[i] * 0.35f + rawBands[i] * 0.65f;
                    else
                        _smoothBands[i] = _smoothBands[i] * 0.78f + rawBands[i] * 0.22f;

                    _latest.Bands[i] = _smoothBands[i];
                    if (_smoothBands[i] > peak) peak = _smoothBands[i];

                    if (i < 6) bass += _smoothBands[i];
                    else if (i < 18) mid += _smoothBands[i];
                    else treble += _smoothBands[i];
                }
                _latest.Bass = Math.Min(1f, bass / 6f);
                _latest.Mid = Math.Min(1f, mid / 12f);
                _latest.Treble = Math.Min(1f, treble / 14f);
                _latest.Peak = peak;
            }
        }

        public void Dispose()
        {
            Stop();
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct WAVEFORMATEX
        {
            public ushort wFormatTag;
            public ushort nChannels;
            public uint nSamplesPerSec;
            public uint nAvgBytesPerSec;
            public ushort nBlockAlign;
            public ushort wBitsPerSample;
            public ushort cbSize;
        }

        [ComImport]
        [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDeviceEnumerator
        {
            int EnumAudioEndpoints(int dataFlow, int dwStateMask, out IntPtr ppDevices);
            int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice ppDevice);
            int GetDevice(string pwstrId, out IMMDevice ppDevice);
            int RegisterEndpointNotificationCallback(IntPtr pClient);
            int UnregisterEndpointNotificationCallback(IntPtr pClient);
        }

        [ComImport]
        [Guid("D666063F-1587-4E43-81F1-B948E807363F")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDevice
        {
            int Activate(ref Guid iid, int dwClsCtx, IntPtr pActivationParams, [MarshalAs(UnmanagedType.IUnknown)] out object ppInterface);
            int OpenPropertyStore(int stgmAccess, out IntPtr ppProperties);
            int GetId([MarshalAs(UnmanagedType.LPWStr)] out string ppstrId);
            int GetState(out int pdwState);
        }

        [ComImport]
        [Guid("1CB9AD4C-DBFA-4C32-B178-C2F568A703B2")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioClient
        {
            int Initialize(int ShareMode, int StreamFlags, long hnsBufferDuration, long hnsPeriodicity, IntPtr pFormat, IntPtr AudioSessionGuid);
            int GetBufferSize(out uint pNumBufferFrames);
            int GetStreamLatency(out long phnsLatency);
            int GetCurrentPadding(out uint pNumPaddingFrames);
            int IsFormatSupported(int ShareMode, IntPtr pFormat, out IntPtr ppClosestMatch);
            int GetMixFormat(out IntPtr ppDeviceFormat);
            int GetDevicePeriod(out long phnsDefaultDevicePeriod, out long phnsMinimumDevicePeriod);
            int Start();
            int Stop();
            int Reset();
            int SetEventHandle(IntPtr eventHandle);
            int GetService(ref Guid riid, [MarshalAs(UnmanagedType.IUnknown)] out object ppv);
        }

        [ComImport]
        [Guid("C8ADBD64-E71E-48A0-A4DE-185C395CD317")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioCaptureClient
        {
            int GetBuffer(out IntPtr ppData, out uint pNumFramesToRead, out uint pdwFlags, out ulong pu64DevicePosition, out ulong pu64QPCPosition);
            int ReleaseBuffer(uint NumFramesRead);
            int GetNextPacketSize(out uint pNumFramesInNextPacket);
        }
    }
}
