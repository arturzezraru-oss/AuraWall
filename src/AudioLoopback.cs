using System;
using System.Runtime.InteropServices;
using System.Text;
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
        private const int FftMask = FftSize - 1;
        private const int FftStages = 9; // log2(512)
        private const int BandCount = 32;

        private Thread _thread;
        private volatile bool _running;
        private volatile bool _disposed;
        private readonly object _lock = new object();
        private readonly ManualResetEvent _stopEvent = new ManualResetEvent(false);

        private readonly AudioData _latest = new AudioData();
        private volatile float _latestPeak;
        private bool _isDecayedSilent = true;

        // Pre-allocated DSP & ring buffers (zero per-frame heap allocations)
        private readonly float[] _ringBuffer = new float[FftSize];
        private int _ringPos = 0;
        private readonly float[] _smoothBands = new float[BandCount];
        private readonly double[] _fftReal = new double[FftSize];
        private readonly double[] _fftImag = new double[FftSize];
        private readonly double[] _hannWindow = new double[FftSize];
        private readonly int[] _bitRev = new int[FftSize];
        private readonly double[] _stageCos = new double[FftStages];
        private readonly double[] _stageSin = new double[FftStages];
        private readonly float[] _rawBands = new float[BandCount];
        private readonly int[] _bandStartBins = new int[BandCount];
        private readonly int[] _bandEndBins = new int[BandCount];
        private readonly float[] _readBands = new float[BandCount];
        private byte[] _managedBuf = new byte[65536];

        public bool IsActive { get; private set; }
        public string LastError { get; private set; }

        public AudioLoopback()
        {
            // Pre-compute Hann window
            double invNMinus1 = 2.0 * Math.PI / (FftSize - 1);
            for (int i = 0; i < FftSize; i++)
            {
                _hannWindow[i] = 0.5 * (1.0 - Math.Cos(invNMinus1 * i));
            }

            // Pre-compute bit-reversal permutation table
            int j = 0;
            for (int i = 0; i < FftSize; i++)
            {
                _bitRev[i] = j;
                int m = FftSize >> 1;
                while (m >= 1 && j >= m)
                {
                    j -= m;
                    m >>= 1;
                }
                j += m;
            }

            // Pre-compute FFT stage twiddle steps
            for (int stage = 0; stage < FftStages; stage++)
            {
                int s = 1 << stage;
                double angle = -Math.PI / s;
                _stageCos[stage] = Math.Cos(angle);
                _stageSin[stage] = Math.Sin(angle);
            }

            // Pre-compute logarithmic band bin boundaries
            int half = FftSize >> 1;
            for (int b = 0; b < BandCount; b++)
            {
                int startBin = (int)Math.Floor(Math.Pow(half, (double)b / BandCount));
                int endBin = (int)Math.Floor(Math.Pow(half, (double)(b + 1) / BandCount));
                if (startBin < 1) startBin = 1;
                if (endBin <= startBin) endBin = startBin + 1;
                if (endBin > half) endBin = half;
                _bandStartBins[b] = startBin;
                _bandEndBins[b] = endBin;
            }
        }

        public void Start()
        {
            if (_running || _disposed) return;
            _running = true;
            try { _stopEvent.Reset(); } catch { }
            _thread = new Thread(CaptureLoop);
            _thread.IsBackground = true;
            _thread.Name = "AuraWall_WASAPI";
            _thread.SetApartmentState(ApartmentState.MTA);
            _thread.Start();
        }

        public void Stop()
        {
            if (!_running)
            {
                IsActive = false;
                return;
            }
            _running = false;
            try { _stopEvent.Set(); } catch { }
            Thread t = _thread;
            if (t != null && t.IsAlive && Thread.CurrentThread != t)
            {
                t.Join(250);
            }
            IsActive = false;
        }

        public float GetLatestPeak()
        {
            return _latestPeak;
        }

        public void CopyLatestTo(AudioData target)
        {
            if (target == null) return;
            lock (_lock)
            {
                Buffer.BlockCopy(_latest.Bands, 0, target.Bands, 0, BandCount * sizeof(float));
                target.Bass = _latest.Bass;
                target.Mid = _latest.Mid;
                target.Treble = _latest.Treble;
                target.Peak = _latest.Peak;
            }
        }

        public AudioData GetLatest()
        {
            AudioData copy = new AudioData();
            CopyLatestTo(copy);
            return copy;
        }

        // Zero-intermediate-allocation JSON serializer for high-frequency audio telemetry
        public string FormatLatestJson(float sensitivity, StringBuilder sb, out bool isSilent)
        {
            float bass, mid, treble, peak;
            lock (_lock)
            {
                peak = _latest.Peak;
                if (peak < 0.002f)
                {
                    isSilent = true;
                    bass = 0f;
                    mid = 0f;
                    treble = 0f;
                    Array.Clear(_readBands, 0, BandCount);
                }
                else
                {
                    isSilent = false;
                    Buffer.BlockCopy(_latest.Bands, 0, _readBands, 0, BandCount * sizeof(float));
                    bass = _latest.Bass;
                    mid = _latest.Mid;
                    treble = _latest.Treble;
                }
            }

            bool scale = !isSilent && Math.Abs(sensitivity - 1.0f) > 0.01f;
            if (scale)
            {
                bass = bass * sensitivity; if (bass > 1f) bass = 1f;
                mid = mid * sensitivity; if (mid > 1f) mid = 1f;
                treble = treble * sensitivity; if (treble > 1f) treble = 1f;
                peak = peak * sensitivity; if (peak > 1f) peak = 1f;
            }

            sb.Length = 0;
            sb.Append("{\"__t\":\"a\",\"bands\":[");
            for (int i = 0; i < BandCount; i++)
            {
                if (i > 0) sb.Append(',');
                float v = _readBands[i];
                if (scale)
                {
                    v = v * sensitivity;
                    if (v > 1f) v = 1f;
                }
                AppendUnitFloat3(sb, v);
            }
            sb.Append("],\"bass\":");
            AppendUnitFloat3(sb, bass);
            sb.Append(",\"mid\":");
            AppendUnitFloat3(sb, mid);
            sb.Append(",\"treble\":");
            AppendUnitFloat3(sb, treble);
            sb.Append(",\"peak\":");
            AppendUnitFloat3(sb, peak);
            sb.Append('}');
            return sb.ToString();
        }

        // Appends a [0..1] float with 3 decimal digits directly as chars (0 allocations)
        private static void AppendUnitFloat3(StringBuilder sb, float v)
        {
            if (v <= 0.0005f)
            {
                sb.Append('0');
                return;
            }
            if (v >= 0.9995f)
            {
                sb.Append('1');
                return;
            }
            int scaled = (int)(v * 1000f + 0.5f);
            if (scaled <= 0)
            {
                sb.Append('0');
                return;
            }
            if (scaled >= 1000)
            {
                sb.Append('1');
                return;
            }
            sb.Append("0.");
            int d1 = scaled / 100;
            int rem = scaled - d1 * 100;
            int d2 = rem / 10;
            int d3 = rem - d2 * 10;
            sb.Append((char)('0' + d1));
            if (d2 != 0 || d3 != 0)
            {
                sb.Append((char)('0' + d2));
                if (d3 != 0) sb.Append((char)('0' + d3));
            }
        }

        private void CaptureLoop()
        {
            while (_running)
            {
                RunCaptureSession();
                if (_running)
                {
                    // Auto-reconnect after audio device switch/unplug (wakes immediately on Stop())
                    if (_stopEvent.WaitOne(2000)) break;
                }
            }
        }

        private void RunCaptureSession()
        {
            IMMDeviceEnumerator enumerator = null;
            IMMDevice device = null;
            IAudioClient audioClient = null;
            IAudioCaptureClient captureClient = null;
            IntPtr formatPtr = IntPtr.Zero;
            bool clientStarted = false;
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
                formatPtr = IntPtr.Zero;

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
                clientStarted = true;
                IsActive = true;

                while (_running)
                {
                    if (_stopEvent.WaitOne(16)) break;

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
                            int count = (int)numFrames;
                            if (count >= FftSize)
                            {
                                Array.Clear(_ringBuffer, 0, FftSize);
                                _ringPos = 0;
                            }
                            else
                            {
                                for (int i = 0; i < count; i++)
                                {
                                    _ringBuffer[_ringPos] = 0f;
                                    _ringPos = (_ringPos + 1) & FftMask;
                                }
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
                if (formatPtr != IntPtr.Zero) { try { Marshal.FreeCoTaskMem(formatPtr); } catch { } }
                if (clientStarted && audioClient != null) { try { audioClient.Stop(); } catch { } }
                if (captureClient != null) { try { Marshal.ReleaseComObject(captureClient); } catch { } }
                if (audioClient != null) { try { Marshal.ReleaseComObject(audioClient); } catch { } }
                if (device != null) { try { Marshal.ReleaseComObject(device); } catch { } }
                if (enumerator != null) { try { Marshal.ReleaseComObject(enumerator); } catch { } }
            }
        }

        private void ProcessSamplesSafe(IntPtr dataPtr, int frames, int channels, int bitsPerSample, int stride, bool isFloat)
        {
            if (frames <= 0 || channels <= 0 || stride <= 0) return;
            int totalBytes = frames * stride;
            if (totalBytes <= 0 || totalBytes > 1048576) return;
            if (_managedBuf.Length < totalBytes) _managedBuf = new byte[totalBytes];

            Marshal.Copy(dataPtr, _managedBuf, 0, totalBytes);

            int bytesPerSample = bitsPerSample >> 3;
            if (bytesPerSample <= 0) return;

            float invChannels = 1f / channels;
            byte[] buf = _managedBuf;
            float[] ring = _ringBuffer;
            int pos = _ringPos;

            // If packet has more frames than FftSize, only the most recent FftSize frames affect the FFT window
            int startFrame = frames > FftSize ? (frames - FftSize) : 0;

            if (isFloat && bitsPerSample == 32 && channels * 4 <= stride)
            {
                for (int i = startFrame; i < frames; i++)
                {
                    int frameOffset = i * stride;
                    float mono = 0f;
                    for (int c = 0; c < channels; c++)
                    {
                        mono += BitConverter.ToSingle(buf, frameOffset + (c << 2));
                    }
                    mono *= invChannels;
                    if (float.IsNaN(mono) || float.IsInfinity(mono)) mono = 0f;
                    ring[pos] = mono;
                    pos = (pos + 1) & FftMask;
                }
            }
            else if (bitsPerSample == 16 && channels * 2 <= stride)
            {
                const float invInt16 = 1f / 32768f;
                float scale = invInt16 * invChannels;
                for (int i = startFrame; i < frames; i++)
                {
                    int frameOffset = i * stride;
                    float mono = 0f;
                    for (int c = 0; c < channels; c++)
                    {
                        mono += BitConverter.ToInt16(buf, frameOffset + (c << 1));
                    }
                    mono *= scale;
                    ring[pos] = mono;
                    pos = (pos + 1) & FftMask;
                }
            }
            _ringPos = pos;
        }

        private void DecaySpectrum()
        {
            if (_isDecayedSilent) return;
            lock (_lock)
            {
                float peak = 0f;
                for (int i = 0; i < BandCount; i++)
                {
                    float v = _smoothBands[i] * 0.85f;
                    if (v < 0.001f) v = 0f;
                    _smoothBands[i] = v;
                    _latest.Bands[i] = v;
                    if (v > peak) peak = v;
                }
                _latest.Bass = _latest.Bass < 0.001f ? 0f : _latest.Bass * 0.85f;
                _latest.Mid = _latest.Mid < 0.001f ? 0f : _latest.Mid * 0.85f;
                _latest.Treble = _latest.Treble < 0.001f ? 0f : _latest.Treble * 0.85f;
                _latest.Peak = peak;
                _latestPeak = peak;
                if (peak == 0f)
                {
                    _latest.Bass = 0f;
                    _latest.Mid = 0f;
                    _latest.Treble = 0f;
                    _isDecayedSilent = true;
                }
            }
        }

        private void ComputeSpectrum()
        {
            double[] real = _fftReal;
            double[] imag = _fftImag;
            double[] hann = _hannWindow;
            float[] ring = _ringBuffer;
            int[] bitRev = _bitRev;
            int ringStart = _ringPos;

            // Combined Hann windowing + bit-reversal scatter in a single pass
            double energyCheck = 0.0;
            for (int i = 0; i < FftSize; i++)
            {
                float sample = ring[(ringStart + i) & FftMask];
                energyCheck += sample * sample;
                int dst = bitRev[i];
                real[dst] = sample * hann[i];
                imag[dst] = 0.0;
            }

            // Fast-path true digital silence -> decay smoothly without running 512-pt FFT
            if (energyCheck < 1e-10)
            {
                DecaySpectrum();
                return;
            }

            // Iterative Cooley-Tukey FFT using pre-computed stage twiddles
            for (int stage = 0; stage < FftStages; stage++)
            {
                int s = 1 << stage;
                int step = s << 1;
                double wStepR = _stageCos[stage];
                double wStepI = _stageSin[stage];
                for (int k = 0; k < FftSize; k += step)
                {
                    double wR = 1.0;
                    double wI = 0.0;
                    for (int m = 0; m < s; m++)
                    {
                        int even = k + m;
                        int odd = even + s;
                        double oR = real[odd];
                        double oI = imag[odd];
                        double tR = wR * oR - wI * oI;
                        double tI = wR * oI + wI * oR;
                        double eR = real[even];
                        double eI = imag[even];
                        real[odd] = eR - tR;
                        imag[odd] = eI - tI;
                        real[even] = eR + tR;
                        imag[even] = eI + tI;
                        double nextWR = wR * wStepR - wI * wStepI;
                        wI = wR * wStepI + wI * wStepR;
                        wR = nextWR;
                    }
                }
            }

            // Map 256 bins into 32 logarithmic bands using pre-computed bin boundaries
            const double normScale = 1.0 / (FftSize * 0.25);
            for (int b = 0; b < BandCount; b++)
            {
                int startBin = _bandStartBins[b];
                int endBin = _bandEndBins[b];
                double sum = 0.0;
                for (int bin = startBin; bin < endBin; bin++)
                {
                    double re = real[bin];
                    double im = imag[bin];
                    sum += Math.Sqrt(re * re + im * im) * normScale;
                }
                double avg = sum / (endBin - startBin);
                float val = (float)Math.Min(1.0, Math.Pow(avg * 2.4, 0.65));
                _rawBands[b] = val;
            }

            _isDecayedSilent = false;
            lock (_lock)
            {
                float bass = 0f, mid = 0f, treble = 0f, peak = 0f;
                for (int i = 0; i < BandCount; i++)
                {
                    float raw = _rawBands[i];
                    float cur = _smoothBands[i];
                    // Fast attack, smooth release
                    cur = (raw > cur) ? (cur * 0.35f + raw * 0.65f) : (cur * 0.78f + raw * 0.22f);
                    _smoothBands[i] = cur;
                    _latest.Bands[i] = cur;
                    if (cur > peak) peak = cur;

                    if (i < 6) bass += cur;
                    else if (i < 18) mid += cur;
                    else treble += cur;
                }
                _latest.Bass = bass > 6f ? 1f : (bass / 6f);
                _latest.Mid = mid > 12f ? 1f : (mid / 12f);
                _latest.Treble = treble > 14f ? 1f : (treble / 14f);
                _latest.Peak = peak;
                _latestPeak = peak;
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            Stop();
            try { _stopEvent.Close(); } catch { }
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
