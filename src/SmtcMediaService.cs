using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;

namespace AuraWall
{
    public sealed class MediaSessionSnapshot
    {
        public string Id;
        public string SourceName;
        public string Title;
        public string Artist;
        public string FullTrack;
        public bool IsPlaying;
        public int PositionSec;
        public int DurationSec;
        public Bitmap Thumbnail;
    }

    /// <summary>
    /// Native in-process Windows 10/11 SMTC (GlobalSystemMediaTransportControlsSessionManager) bridge.
    /// Zero external NuGet packages, zero PowerShell spawns, strictly C# 5 reflection over WinRT.
    /// Detects YouTube, YouTube Music, SoundCloud, Twitch, Spotify, Apple Music, VLC, Telegram,
    /// and EVERY browser (Chrome, Edge, Firefox, Opera, Opera GX, Brave, Vivaldi, Zen, Arc, Yandex, etc.)
    /// — including background tabs, real Play/Pause status, real timeline progress, and live album art!
    /// </summary>
    public static class SmtcMediaService
    {
        private static readonly object _initLock = new object();
        private static bool _initTried = false;
        private static object _sessionManager = null;
        private static MethodInfo _asTaskGeneric = null;
        private static MethodInfo _asStreamForRead = null;
        private static Type _sessionMgrType = null;
        private static Type _mediaPropsType = null;
        private static Type _streamWithContentType = null;

        private static readonly object _thumbLock = new object();
        private static string _cachedThumbKey = "";
        private static Bitmap _cachedThumbBmp = null;

        private static readonly object _snapLock = new object();
        private static List<MediaSessionSnapshot> _lastSessions = new List<MediaSessionSnapshot>();

        private static bool EnsureInitialized()
        {
            if (_sessionManager != null) return true;
            lock (_initLock)
            {
                if (_sessionManager != null) return true;
                if (_initTried) return false;
                _initTried = true;
                try
                {
                    Assembly wrAsm = Assembly.Load("System.Runtime.WindowsRuntime, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089");
                    Type extType = wrAsm.GetType("System.WindowsRuntimeSystemExtensions");
                    if (extType == null) return false;
                    MethodInfo[] methods = extType.GetMethods(BindingFlags.Public | BindingFlags.Static);
                    for (int i = 0; i < methods.Length; i++)
                    {
                        MethodInfo m = methods[i];
                        if (m.Name == "AsTask" && m.IsGenericMethodDefinition)
                        {
                            ParameterInfo[] ps = m.GetParameters();
                            if (ps.Length == 1 && ps[0].ParameterType.Name == "IAsyncOperation`1")
                            {
                                _asTaskGeneric = m;
                                break;
                            }
                        }
                    }
                    Type ioExtType = wrAsm.GetType("System.IO.WindowsRuntimeStreamExtensions");
                    if (ioExtType != null)
                    {
                        MethodInfo[] ioMethods = ioExtType.GetMethods(BindingFlags.Public | BindingFlags.Static);
                        for (int i = 0; i < ioMethods.Length; i++)
                        {
                            MethodInfo m = ioMethods[i];
                            if (m.Name == "AsStreamForRead" && m.GetParameters().Length == 1)
                            {
                                _asStreamForRead = m;
                                break;
                            }
                        }
                    }
                    if (_asTaskGeneric == null) return false;

                    _sessionMgrType = Type.GetType("Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager, Windows.Media.Control, ContentType=WindowsRuntime");
                    _mediaPropsType = Type.GetType("Windows.Media.Control.GlobalSystemMediaTransportControlsSessionMediaProperties, Windows.Media.Control, ContentType=WindowsRuntime");
                    _streamWithContentType = Type.GetType("Windows.Storage.Streams.IRandomAccessStreamWithContentType, Windows.Storage.Streams, ContentType=WindowsRuntime");
                    if (_sessionMgrType == null || _mediaPropsType == null) return false;

                    MethodInfo reqAsync = _sessionMgrType.GetMethod("RequestAsync", BindingFlags.Public | BindingFlags.Static);
                    if (reqAsync == null) return false;
                    object op = reqAsync.Invoke(null, null);
                    _sessionManager = AwaitWinRt(op, _sessionMgrType, 2500);
                    return _sessionManager != null;
                }
                catch
                {
                    return false;
                }
            }
        }

        private static object AwaitWinRt(object winRtAsyncOp, Type resultType, int timeoutMs)
        {
            if (winRtAsyncOp == null || _asTaskGeneric == null || resultType == null) return null;
            try
            {
                MethodInfo closed = _asTaskGeneric.MakeGenericMethod(new Type[] { resultType });
                Task t = (Task)closed.Invoke(null, new object[] { winRtAsyncOp });
                if (t == null) return null;
                if (!t.Wait(timeoutMs)) return null;
                PropertyInfo resProp = t.GetType().GetProperty("Result");
                return resProp != null ? resProp.GetValue(t, null) : null;
            }
            catch { return null; }
        }

        public static string MapFriendlySourceName(string aumid)
        {
            if (string.IsNullOrWhiteSpace(aumid)) return "Media";
            string s = aumid.Trim();
            string lo = s.ToLowerInvariant();
            if (lo.Contains("chrome") && !lo.Contains("chromium")) return "Chrome";
            if (lo.Contains("chromium")) return "Chromium";
            if (lo.Contains("msedge") || lo.Contains("microsoftedge") || lo.Contains("edge")) return "Edge";
            if (lo.Contains("operagx") || lo.Contains("opera gx")) return "Opera GX";
            if (lo.Contains("opera")) return "Opera";
            if (lo.Contains("brave")) return "Brave";
            if (lo.Contains("firefox") || lo.Contains("308046b0af4a39cb")) return "Firefox";
            if (lo.Contains("vivaldi")) return "Vivaldi";
            if (lo.Contains("zen")) return "Zen";
            if (lo.Contains("floorp")) return "Floorp";
            if (lo.Contains("waterfox")) return "Waterfox";
            if (lo.Contains("librewolf")) return "LibreWolf";
            if (lo.Contains("arc")) return "Arc";
            if (lo.Contains("thorium")) return "Thorium";
            if (lo.Contains("yandex") && lo.Contains("music")) return "Yandex Music";
            if (lo.Contains("yandex") || lo.Contains("browser.exe")) return "Yandex Browser";
            if (lo.Contains("spotify")) return "Spotify";
            if (lo.Contains("applemusic") || lo.Contains("apple.music")) return "Apple Music";
            if (lo.Contains("youtube") || lo.Contains("ytmdesktop") || lo.Contains("pear")) return "YouTube Music";
            if (lo.Contains("soundcloud")) return "SoundCloud";
            if (lo.Contains("vlc")) return "VLC";
            if (lo.Contains("potplayer")) return "PotPlayer";
            if (lo.Contains("mpv")) return "MPV";
            if (lo.Contains("mpc-hc") || lo.Contains("mpc-be")) return "MPC";
            if (lo.Contains("aimp")) return "AIMP";
            if (lo.Contains("foobar")) return "Foobar2000";
            if (lo.Contains("musicbee")) return "MusicBee";
            if (lo.Contains("tidal")) return "TIDAL";
            if (lo.Contains("deezer")) return "Deezer";
            if (lo.Contains("telegram")) return "Telegram";
            if (lo.Contains("discord")) return "Discord";
            if (lo.Contains("zunemusic") || lo.Contains("mediaplayer")) return "Media Player";

            int slash = Math.Max(s.LastIndexOf('\\'), s.LastIndexOf('/'));
            if (slash >= 0 && slash + 1 < s.Length) s = s.Substring(slash + 1);
            int bang = s.IndexOf('!');
            if (bang > 0) s = s.Substring(0, bang);
            int us = s.IndexOf('_');
            if (us > 0) s = s.Substring(0, us);
            if (s.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) s = s.Substring(0, s.Length - 4);
            return string.IsNullOrWhiteSpace(s) ? "Media" : s;
        }

        private static Bitmap TryExtractThumbnail(object mediaProps, string cacheKey)
        {
            lock (_thumbLock)
            {
                if (_cachedThumbKey == cacheKey && _cachedThumbBmp != null)
                    return _cachedThumbBmp;
            }
            if (mediaProps == null || _streamWithContentType == null || _asStreamForRead == null) return null;
            try
            {
                PropertyInfo thProp = mediaProps.GetType().GetProperty("Thumbnail");
                object thumbRef = thProp != null ? thProp.GetValue(mediaProps, null) : null;
                if (thumbRef == null) return null;
                MethodInfo openRead = thumbRef.GetType().GetMethod("OpenReadAsync");
                if (openRead == null) return null;
                object op = openRead.Invoke(thumbRef, null);
                object winRtStream = AwaitWinRt(op, _streamWithContentType, 1200);
                if (winRtStream == null) return null;
                try
                {
                    using (Stream s = (Stream)_asStreamForRead.Invoke(null, new object[] { winRtStream }))
                    {
                        if (s == null) return null;
                        using (MemoryStream ms = new MemoryStream())
                        {
                            s.CopyTo(ms);
                            if (ms.Length < 16) return null;
                            ms.Position = 0;
                            using (Image raw = Image.FromStream(ms))
                            {
                                // Center-crop square 104x104 high-DPI cover bitmap (handles 16:9 YouTube thumbnails cleanly!)
                                int side = Math.Min(raw.Width, raw.Height);
                                int sx = (raw.Width - side) / 2;
                                int sy = (raw.Height - side) / 2;
                                Bitmap dst = new Bitmap(104, 104, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                                using (Graphics g = Graphics.FromImage(dst))
                                {
                                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                                    g.SmoothingMode = SmoothingMode.HighQuality;
                                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                                    g.DrawImage(raw, new Rectangle(0, 0, 104, 104), new Rectangle(sx, sy, side, side), GraphicsUnit.Pixel);
                                }
                                lock (_thumbLock)
                                {
                                    _cachedThumbKey = cacheKey;
                                    _cachedThumbBmp = dst;
                                }
                                return dst;
                            }
                        }
                    }
                }
                finally
                {
                    IDisposable disp = winRtStream as IDisposable;
                    if (disp != null) try { disp.Dispose(); } catch { }
                }
            }
            catch { return null; }
        }

        private static string CleanTitle(string title)
        {
            if (string.IsNullOrWhiteSpace(title)) return "";
            string s = title.Trim();
            if (s.StartsWith("("))
            {
                int closeIdx = s.IndexOf(") ", StringComparison.Ordinal);
                if (closeIdx > 1 && closeIdx <= 6)
                {
                    bool allDigits = true;
                    for (int ci = 1; ci < closeIdx; ci++)
                        if (s[ci] < '0' || s[ci] > '9') { allDigits = false; break; }
                    if (allDigits) s = s.Substring(closeIdx + 2).Trim();
                }
            }
            return s;
        }

        public static List<MediaSessionSnapshot> GetAllSessions()
        {
            List<MediaSessionSnapshot> list = new List<MediaSessionSnapshot>();
            if (!EnsureInitialized()) return list;
            try
            {
                MethodInfo getSessions = _sessionManager.GetType().GetMethod("GetSessions");
                IEnumerable sessions = getSessions != null ? (IEnumerable)getSessions.Invoke(_sessionManager, null) : null;
                if (sessions == null) return list;

                foreach (object sess in sessions)
                {
                    if (sess == null) continue;
                    try
                    {
                        PropertyInfo aumidProp = sess.GetType().GetProperty("SourceAppUserModelId");
                        string aumid = aumidProp != null ? Convert.ToString(aumidProp.GetValue(sess, null) ?? "") : "";
                        string friendly = MapFriendlySourceName(aumid);

                        bool isPlaying = false;
                        MethodInfo getPb = sess.GetType().GetMethod("GetPlaybackInfo");
                        object pb = getPb != null ? getPb.Invoke(sess, null) : null;
                        if (pb != null)
                        {
                            PropertyInfo stProp = pb.GetType().GetProperty("PlaybackStatus");
                            object stVal = stProp != null ? stProp.GetValue(pb, null) : null;
                            if (stVal != null)
                            {
                                string stStr = stVal.ToString();
                                isPlaying = stStr.Equals("Playing", StringComparison.OrdinalIgnoreCase) || stStr == "4";
                            }
                        }

                        string title = "", artist = "";
                        object props = null;
                        MethodInfo getProps = sess.GetType().GetMethod("TryGetMediaPropertiesAsync");
                        if (getProps != null)
                        {
                            props = AwaitWinRt(getProps.Invoke(sess, null), _mediaPropsType, 900);
                            if (props != null)
                            {
                                PropertyInfo tp = props.GetType().GetProperty("Title");
                                PropertyInfo ap = props.GetType().GetProperty("Artist");
                                title = CleanTitle(tp != null ? Convert.ToString(tp.GetValue(props, null) ?? "") : "");
                                artist = (ap != null ? Convert.ToString(ap.GetValue(props, null) ?? "") : "").Trim();
                            }
                        }
                        if (string.IsNullOrEmpty(title) && string.IsNullOrEmpty(artist)) continue;

                        int posSec = 0, durSec = 0;
                        MethodInfo getTl = sess.GetType().GetMethod("GetTimelineProperties");
                        object tl = getTl != null ? getTl.Invoke(sess, null) : null;
                        if (tl != null)
                        {
                            PropertyInfo posP = tl.GetType().GetProperty("Position");
                            PropertyInfo endP = tl.GetType().GetProperty("EndTime");
                            PropertyInfo updP = tl.GetType().GetProperty("LastUpdatedTime");
                            if (posP != null && endP != null)
                            {
                                TimeSpan posTs = (TimeSpan)posP.GetValue(tl, null);
                                TimeSpan endTs = (TimeSpan)endP.GetValue(tl, null);
                                double pSec = posTs.TotalSeconds;
                                if (isPlaying && updP != null)
                                {
                                    object updObj = updP.GetValue(tl, null);
                                    if (updObj is DateTimeOffset)
                                    {
                                        double since = (DateTimeOffset.UtcNow - (DateTimeOffset)updObj).TotalSeconds;
                                        if (since > 0 && since < 600) pSec += since;
                                    }
                                }
                                durSec = Math.Max(0, (int)Math.Round(endTs.TotalSeconds));
                                posSec = Math.Max(0, Math.Min(durSec > 0 ? durSec : 86400, (int)Math.Round(pSec)));
                            }
                        }

                        string fullTrack = !string.IsNullOrEmpty(artist) && !string.IsNullOrEmpty(title)
                            ? (artist + " - " + title)
                            : (!string.IsNullOrEmpty(title) ? title : artist);

                        string thumbKey = aumid + "|" + title + "|" + artist;
                        Bitmap thumb = TryExtractThumbnail(props, thumbKey);

                        list.Add(new MediaSessionSnapshot
                        {
                            Id = aumid,
                            SourceName = friendly,
                            Title = title,
                            Artist = artist,
                            FullTrack = fullTrack,
                            IsPlaying = isPlaying,
                            PositionSec = posSec,
                            DurationSec = durSec,
                            Thumbnail = thumb
                        });
                    }
                    catch { }
                }

                lock (_snapLock) { _lastSessions = list; }
            }
            catch { }
            return list;
        }

        public static List<MediaSessionSnapshot> GetCachedSessions()
        {
            lock (_snapLock) { return new List<MediaSessionSnapshot>(_lastSessions); }
        }

        public static MediaSessionSnapshot GetActiveSession(string preferredSourceId)
        {
            List<MediaSessionSnapshot> all = GetAllSessions();
            if (all.Count == 0) return null;

            // 1. If user explicitly picked a player/browser, prefer it
            if (!string.IsNullOrWhiteSpace(preferredSourceId))
            {
                string pref = preferredSourceId.Trim();
                for (int i = 0; i < all.Count; i++)
                {
                    if (all[i].Id.Equals(pref, StringComparison.OrdinalIgnoreCase) ||
                        all[i].SourceName.Equals(pref, StringComparison.OrdinalIgnoreCase) ||
                        all[i].Id.IndexOf(pref, StringComparison.OrdinalIgnoreCase) >= 0)
                        return all[i];
                }
            }

            // 2. Prefer any session actively Playing right now
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].IsPlaying) return all[i];
            }

            // 3. Fall back to Windows current session or first available
            return all[0];
        }

        public static bool SendCommand(string preferredSourceId, string command)
        {
            if (!EnsureInitialized()) return false;
            try
            {
                MethodInfo getSessions = _sessionManager.GetType().GetMethod("GetSessions");
                IEnumerable sessions = getSessions != null ? (IEnumerable)getSessions.Invoke(_sessionManager, null) : null;
                if (sessions == null) return false;

                object chosen = null;
                object firstPlaying = null;
                object firstAny = null;
                foreach (object sess in sessions)
                {
                    if (sess == null) continue;
                    if (firstAny == null) firstAny = sess;
                    PropertyInfo aumidProp = sess.GetType().GetProperty("SourceAppUserModelId");
                    string aumid = aumidProp != null ? Convert.ToString(aumidProp.GetValue(sess, null) ?? "") : "";
                    string friendly = MapFriendlySourceName(aumid);

                    if (!string.IsNullOrWhiteSpace(preferredSourceId))
                    {
                        if (aumid.Equals(preferredSourceId, StringComparison.OrdinalIgnoreCase) ||
                            friendly.Equals(preferredSourceId, StringComparison.OrdinalIgnoreCase) ||
                            aumid.IndexOf(preferredSourceId, StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            chosen = sess;
                            break;
                        }
                    }

                    if (firstPlaying == null)
                    {
                        MethodInfo getPb = sess.GetType().GetMethod("GetPlaybackInfo");
                        object pb = getPb != null ? getPb.Invoke(sess, null) : null;
                        if (pb != null)
                        {
                            PropertyInfo stProp = pb.GetType().GetProperty("PlaybackStatus");
                            object stVal = stProp != null ? stProp.GetValue(pb, null) : null;
                            if (stVal != null && (stVal.ToString().Equals("Playing", StringComparison.OrdinalIgnoreCase) || stVal.ToString() == "4"))
                                firstPlaying = sess;
                        }
                    }
                }

                object target = chosen ?? firstPlaying ?? firstAny;
                if (target == null) return false;

                string methodName = command == "next" ? "TrySkipNextAsync" : (command == "prev" ? "TrySkipPreviousAsync" : "TryTogglePlayPauseAsync");
                MethodInfo cmd = target.GetType().GetMethod(methodName);
                if (cmd == null) return false;
                object op = cmd.Invoke(target, null);
                object res = AwaitWinRt(op, typeof(bool), 900);
                return res is bool && (bool)res;
            }
            catch { return false; }
        }
    }
}
