using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AuraWall
{
    /// <summary>
    /// Frame-rate independent, interruptible 1D damped harmonic spring solver.
    /// Uses sub-stepped semi-implicit Euler integration so velocity is preserved
    /// across mid-flight target reversals and stability holds at 60/120/144/240Hz.
    /// </summary>
    public sealed class Spring1D
    {
        private const float MaxSubStep = 1f / 240f;
        private const int MaxSubSteps = 12;

        public float Value { get; set; }
        public float Target { get; set; }
        public float Velocity { get; set; }
        public float Stiffness { get; set; }
        public float Damping { get; set; }
        public float Epsilon { get; set; }

        public Spring1D(float initial, float stiffness, float damping)
            : this(initial, stiffness, damping, 0.001f)
        {
        }

        public Spring1D(float initial, float stiffness, float damping, float epsilon)
        {
            Value = initial;
            Target = initial;
            Velocity = 0f;
            Stiffness = stiffness;
            Damping = damping;
            Epsilon = epsilon > 0f ? epsilon : 0.001f;
        }

        /// <summary>
        /// Crisp UI popovers, buttons, toggles, and radial sector feedback (~170ms).
        /// </summary>
        public static Spring1D Snappy(float initial)
        {
            return new Spring1D(initial, 420f, 32f, 0.001f);
        }

        /// <summary>
        /// Smooth dock magnification, sliding pills, eye-tracking, and panels (~220ms).
        /// </summary>
        public static Spring1D Fluid(float initial)
        {
            return new Spring1D(initial, 280f, 26f, 0.001f);
        }

        /// <summary>
        /// Playful Dynamic Island entrance and interactive poke bounce feedback.
        /// </summary>
        public static Spring1D Bouncy(float initial)
        {
            return new Spring1D(initial, 340f, 20f, 0.001f);
        }

        /// <summary>
        /// Returns true when the spring is within Epsilon of Target and nearly stationary.
        /// </summary>
        public bool IsSettled
        {
            get
            {
                float velEps = Epsilon * 8f;
                if (velEps < 0.004f) velEps = 0.004f;
                return Math.Abs(Target - Value) <= Epsilon && Math.Abs(Velocity) <= velEps;
            }
        }

        /// <summary>
        /// Immediately snaps Value and Target to v and clears Velocity.
        /// </summary>
        public void Snap(float v)
        {
            Value = v;
            Target = v;
            Velocity = 0f;
        }

        /// <summary>
        /// Injects instantaneous velocity (e.g. poke or gesture flick) without altering Target.
        /// </summary>
        public void Impulse(float velocityDelta)
        {
            Velocity += velocityDelta;
        }

        /// <summary>
        /// Advances the spring by dt seconds (clamped to [0, 0.05]).
        /// Returns true while still moving, or false once settled at Target.
        /// </summary>
        public bool Step(float dt)
        {
            if (IsSettled)
            {
                Value = Target;
                Velocity = 0f;
                return false;
            }

            if (dt <= 0f) return true;
            if (dt > 0.05f) dt = 0.05f;

            int steps = (int)Math.Ceiling(dt / MaxSubStep);
            if (steps < 1) steps = 1;
            else if (steps > MaxSubSteps) steps = MaxSubSteps;
            float h = dt / steps;

            float x = Value;
            float v = Velocity;
            float t = Target;
            float k = Stiffness;
            float c = Damping;

            for (int i = 0; i < steps; i++)
            {
                float accel = (t - x) * k - v * c;
                v += accel * h;
                x += v * h;
            }

            Value = x;
            Velocity = v;

            if (IsSettled)
            {
                Value = Target;
                Velocity = 0f;
                return false;
            }
            return true;
        }
    }

    /// <summary>
    /// Precision easing curves and interpolation helpers following strong ease-out
    /// design-engineering principles (never ease-in on entrances).
    /// </summary>
    public static class MotionCurves
    {
        public static float Clamp01(float t)
        {
            if (t <= 0f) return 0f;
            if (t >= 1f) return 1f;
            return t;
        }

        public static float Lerp(float a, float b, float t)
        {
            return a + (b - a) * t;
        }

        public static float EaseOutExpo(float t)
        {
            t = Clamp01(t);
            if (t >= 1f) return 1f;
            return 1f - (float)Math.Pow(2.0, -10.0 * t);
        }

        public static float EaseOutQuint(float t)
        {
            t = Clamp01(t);
            float inv = 1f - t;
            return 1f - inv * inv * inv * inv * inv;
        }

        public static float EaseOutCubic(float t)
        {
            t = Clamp01(t);
            float inv = 1f - t;
            return 1f - inv * inv * inv;
        }

        /// <summary>
        /// Drawer / sheet curve: cubic-bezier(0.32, 0.72, 0, 1).
        /// </summary>
        public static float EaseDrawer(float t)
        {
            return EvalCubicBezier(0.32f, 0.72f, 0f, 1f, t);
        }

        /// <summary>
        /// Strong ease-out UI curve: cubic-bezier(0.23, 1, 0.32, 1).
        /// </summary>
        public static float EaseOutEmil(float t)
        {
            return EvalCubicBezier(0.23f, 1f, 0.32f, 1f, t);
        }

        private static float EvalCubicBezier(float x1, float y1, float x2, float y2, float t)
        {
            if (t <= 0f) return 0f;
            if (t >= 1f) return 1f;

            float cx = 3f * x1;
            float bx = 3f * (x2 - x1) - cx;
            float ax = 1f - cx - bx;

            float cy = 3f * y1;
            float by = 3f * (y2 - y1) - cy;
            float ay = 1f - cy - by;

            // Solve X(u) = t via Newton-Raphson with bounded bisection fallback
            float u = t;
            float lo = 0f;
            float hi = 1f;

            for (int i = 0; i < 6; i++)
            {
                float x = ((ax * u + bx) * u + cx) * u - t;
                if (Math.Abs(x) < 1e-5f) break;
                if (x < 0f) lo = u; else hi = u;

                float dx = (3f * ax * u + 2f * bx) * u + cx;
                if (Math.Abs(dx) < 1e-5f)
                {
                    u = 0.5f * (lo + hi);
                }
                else
                {
                    float next = u - x / dx;
                    if (next <= lo || next >= hi) u = 0.5f * (lo + hi);
                    else u = next;
                }
            }

            return Clamp01(((ay * u + by) * u + cy) * u);
        }
    }

    /// <summary>
    /// Single shared ~120Hz WinForms UI-thread frame clock backed by Stopwatch real delta-time.
    /// Automatically enables 1ms multimedia timer resolution only while active and stops
    /// completely when SubscriberCount == 0 for true 0% CPU when idle.
    /// </summary>
    public static class UiFrameClock
    {
        [DllImport("winmm.dll", EntryPoint = "timeBeginPeriod")]
        private static extern uint TimeBeginPeriod(uint uMilliseconds);

        [DllImport("winmm.dll", EntryPoint = "timeEndPeriod")]
        private static extern uint TimeEndPeriod(uint uMilliseconds);

        private static readonly List<Action<float>> _subscribers = new List<Action<float>>();
        private static readonly Stopwatch _sw = new Stopwatch();
        private static Action<float>[] _tickSnapshot = new Action<float>[16];
        private static Timer _timer;
        private static long _lastTicks;
        private static bool _hiResActive;
        private static bool _exitHooked;

        public static int SubscriberCount
        {
            get { return _subscribers.Count; }
        }

        public static bool IsRunning
        {
            get { return _timer != null && _timer.Enabled; }
        }

        public static void Subscribe(Action<float> onFrame)
        {
            if (onFrame == null) return;
            if (_subscribers.Contains(onFrame)) return;

            _subscribers.Add(onFrame);
            EnsureRunning();
        }

        public static void Unsubscribe(Action<float> onFrame)
        {
            if (onFrame == null) return;
            _subscribers.Remove(onFrame);
            if (_subscribers.Count == 0)
            {
                StopClock();
            }
        }

        private static void EnsureRunning()
        {
            if (!_exitHooked)
            {
                _exitHooked = true;
                try { Application.ApplicationExit += OnApplicationExit; } catch { }
            }

            if (_timer == null)
            {
                _timer = new Timer();
                _timer.Interval = 8; // ~120 FPS with timeBeginPeriod(1)
                _timer.Tick += OnTimerTick;
            }

            if (!_timer.Enabled)
            {
                if (!_hiResActive)
                {
                    try { TimeBeginPeriod(1); _hiResActive = true; } catch { }
                }
                _sw.Restart();
                _lastTicks = 0L;
                _timer.Start();
            }
        }

        private static void StopClock()
        {
            if (_timer != null && _timer.Enabled)
            {
                _timer.Stop();
            }
            _sw.Stop();
            if (_hiResActive)
            {
                _hiResActive = false;
                try { TimeEndPeriod(1); } catch { }
            }
        }

        private static void OnTimerTick(object sender, EventArgs e)
        {
            int count = _subscribers.Count;
            if (count == 0)
            {
                StopClock();
                return;
            }

            long now = _sw.ElapsedTicks;
            float dt = (float)((now - _lastTicks) / (double)Stopwatch.Frequency);
            _lastTicks = now;
            if (dt < 0.001f) dt = 0.001f;
            else if (dt > 0.05f) dt = 0.05f;

            if (_tickSnapshot.Length < count)
            {
                _tickSnapshot = new Action<float>[Math.Max(count, _tickSnapshot.Length * 2)];
            }
            for (int i = 0; i < count; i++)
            {
                _tickSnapshot[i] = _subscribers[i];
            }

            for (int i = 0; i < count; i++)
            {
                Action<float> cb = _tickSnapshot[i];
                _tickSnapshot[i] = null;
                if (cb == null) continue;
                try
                {
                    cb(dt);
                }
                catch
                {
                    // Guard clock loop so one subscriber exception cannot stall other UI animations
                }
            }

            if (_subscribers.Count == 0)
            {
                StopClock();
            }
        }

        private static void OnApplicationExit(object sender, EventArgs e)
        {
            _subscribers.Clear();
            StopClock();
            if (_timer != null)
            {
                try { _timer.Dispose(); } catch { }
                _timer = null;
            }
            GdiPool.Clear();
        }
    }

    /// <summary>
    /// Reusable GDI+ geometry helpers and bounded ARGB-keyed SolidBrush/Pen cache
    /// (capped at 128 entries each) for zero-allocation UI rendering.
    /// Do NOT dispose brushes or pens returned by GdiPool.
    /// </summary>
    public static class GdiPool
    {
        private const int MaxEntries = 128;

        private static readonly Dictionary<int, SolidBrush> _brushes = new Dictionary<int, SolidBrush>(MaxEntries);
        private static readonly Queue<int> _brushOrder = new Queue<int>(MaxEntries);

        private static readonly Dictionary<long, Pen> _pens = new Dictionary<long, Pen>(MaxEntries);
        private static readonly Queue<long> _penOrder = new Queue<long>(MaxEntries);

        public static SolidBrush GetBrush(Color color)
        {
            return GetBrush(color.ToArgb());
        }

        public static SolidBrush GetBrush(int argb)
        {
            SolidBrush brush;
            if (_brushes.TryGetValue(argb, out brush))
            {
                return brush;
            }

            while (_brushes.Count >= MaxEntries && _brushOrder.Count > 0)
            {
                int oldKey = _brushOrder.Dequeue();
                SolidBrush oldBrush;
                if (_brushes.TryGetValue(oldKey, out oldBrush))
                {
                    _brushes.Remove(oldKey);
                    try { oldBrush.Dispose(); } catch { }
                }
            }

            brush = new SolidBrush(Color.FromArgb(argb));
            _brushes[argb] = brush;
            _brushOrder.Enqueue(argb);
            return brush;
        }

        public static Pen GetPen(Color color)
        {
            return GetPen(color, 1f);
        }

        public static Pen GetPen(Color color, float width)
        {
            return GetPenInternal(color.ToArgb(), width, false);
        }

        public static Pen GetRoundPen(Color color, float width)
        {
            return GetPenInternal(color.ToArgb(), width, true);
        }

        private static Pen GetPenInternal(int argb, float width, bool roundCaps)
        {
            int wCent = (int)Math.Round(Math.Max(0.1f, width) * 100f);
            uint low = (uint)(wCent & 0x7FFFFFFF) | (roundCaps ? 0x80000000u : 0u);
            long key = ((long)(uint)argb << 32) | (long)low;

            Pen pen;
            if (_pens.TryGetValue(key, out pen))
            {
                return pen;
            }

            while (_pens.Count >= MaxEntries && _penOrder.Count > 0)
            {
                long oldKey = _penOrder.Dequeue();
                Pen oldPen;
                if (_pens.TryGetValue(oldKey, out oldPen))
                {
                    _pens.Remove(oldKey);
                    try { oldPen.Dispose(); } catch { }
                }
            }

            pen = new Pen(Color.FromArgb(argb), wCent / 100f);
            if (roundCaps)
            {
                pen.LineJoin = LineJoin.Round;
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
            }
            _pens[key] = pen;
            _penOrder.Enqueue(key);
            return pen;
        }

        public static GraphicsPath MakeRoundRect(Rectangle r, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            if (r.Width <= 0 || r.Height <= 0) return path;

            int d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
            if (d <= 1)
            {
                path.AddRectangle(r);
                return path;
            }

            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static GraphicsPath MakeRoundRectF(RectangleF r, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            if (r.Width <= 0f || r.Height <= 0f) return path;

            float d = Math.Min(radius * 2f, Math.Min(r.Width, r.Height));
            if (d <= 0.5f)
            {
                path.AddRectangle(r);
                return path;
            }

            path.AddArc(r.X, r.Y, d, d, 180f, 90f);
            path.AddArc(r.Right - d, r.Y, d, d, 270f, 90f);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0f, 90f);
            path.AddArc(r.X, r.Bottom - d, d, d, 90f, 90f);
            path.CloseFigure();
            return path;
        }

        public static void Clear()
        {
            foreach (KeyValuePair<int, SolidBrush> kv in _brushes)
            {
                try { kv.Value.Dispose(); } catch { }
            }
            _brushes.Clear();
            _brushOrder.Clear();

            foreach (KeyValuePair<long, Pen> kv in _pens)
            {
                try { kv.Value.Dispose(); } catch { }
            }
            _pens.Clear();
            _penOrder.Clear();
        }
    }
}
