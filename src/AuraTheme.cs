using System;
using System.Collections.Generic;
using System.Drawing;

namespace AuraWall
{
    /// <summary>
    /// Immutable snapshot of a complete AuraWall Dark Glass theme palette.
    /// Shared as the single source of truth across WebView2 UI, Native Shell,
    /// Control Center, Aura Island, Bento Launcher, Containers, Menus, Widgets, and HUD.
    /// </summary>
    public sealed class AuraThemePalette
    {
        public string Key;
        public string DisplayName;

        public Color Primary;
        public string PrimaryHex;
        public Color Secondary;
        public string SecondaryHex;

        public Color BgVoid;
        public string BgVoidHex;

        public Color GlassDeepTop;
        public Color GlassDeepBot;
        public Color GlassDeep;
        public Color GlassDeepOpaque;

        public Color GlassCard;
        public Color GlassCardOpaque;

        public Color GlassHover;
        public Color GlassHoverOpaque;

        public Color RimBase;
        public Color Rim;
        public Color RimSoft;
        public Color TopSpecular;

        public Color TextPrimary;
        public Color TextSecondary;
        public Color TextMuted;
        public Color TextDim;

        public Color Danger;
        public Color DangerText;

        public string SurfaceGlassCss;
        public string SurfaceTopbarCss;
        public string SurfaceInspectorCss;
        public string SurfaceRecessedHex;
        public string SurfaceCardCss;
        public string SurfaceHoverHex;
        public string TextSecondaryHex;
        public string TextMutedHex;
    }

    /// <summary>
    /// Unified Global Theme Engine for AuraWall.
    /// Zero-allocation reads via Current and monotonic Version counter.
    /// </summary>
    public static class AuraTheme
    {
        private static readonly object _sync = new object();
        private static readonly Dictionary<string, AuraThemePalette> _presets = new Dictionary<string, AuraThemePalette>(StringComparer.OrdinalIgnoreCase);
        private static volatile AuraThemePalette _current;
        private static volatile int _version = 1;

        public static event Action ThemeChanged;

        static AuraTheme()
        {
            // 1. Aura Violet (Signature Obsidian-Violet)
            _presets["violet"] = MakePreset(
                "violet", "Aura Violet",
                Color.FromArgb(139, 92, 246),   // #8B5CF6
                Color.FromArgb(56, 189, 248),   // #38BDF8
                Color.FromArgb(8, 7, 18),       // #080712
                Color.FromArgb(17, 14, 34),     // GlassDeepTop
                Color.FromArgb(12, 10, 26),     // GlassDeepBot
                Color.FromArgb(23, 20, 43),     // GlassCard
                Color.FromArgb(35, 30, 65),     // GlassHover
                Color.FromArgb(175, 160, 255),  // RimBase
                Color.FromArgb(181, 176, 209),  // TextSecondary
                Color.FromArgb(158, 155, 189),  // TextMuted
                Color.FromArgb(107, 104, 138)); // TextDim

            // 2. Glacial Ice (Arctic Cyan-Blue Glass)
            _presets["ice"] = MakePreset(
                "ice", "Glacial Ice",
                Color.FromArgb(56, 189, 248),   // #38BDF8
                Color.FromArgb(103, 232, 249),  // #67E8F9
                Color.FromArgb(5, 11, 18),      // #050B12
                Color.FromArgb(11, 23, 38),     // GlassDeepTop
                Color.FromArgb(7, 16, 28),      // GlassDeepBot
                Color.FromArgb(15, 31, 50),     // GlassCard
                Color.FromArgb(23, 47, 74),     // GlassHover
                Color.FromArgb(125, 211, 252),  // RimBase
                Color.FromArgb(186, 214, 232),  // TextSecondary
                Color.FromArgb(148, 180, 204),  // TextMuted
                Color.FromArgb(94, 128, 154));  // TextDim

            // 3. Neon Ribbons (Electric Magenta-Orchid Glass)
            _presets["magenta"] = MakePreset(
                "magenta", "Neon Ribbons",
                Color.FromArgb(232, 121, 249),  // #E879F9
                Color.FromArgb(129, 140, 248),  // #818CF8
                Color.FromArgb(13, 6, 18),      // #0D0612
                Color.FromArgb(27, 13, 38),     // GlassDeepTop
                Color.FromArgb(18, 8, 27),      // GlassDeepBot
                Color.FromArgb(37, 19, 51),     // GlassCard
                Color.FromArgb(54, 28, 74),     // GlassHover
                Color.FromArgb(240, 171, 252),  // RimBase
                Color.FromArgb(214, 186, 224),  // TextSecondary
                Color.FromArgb(186, 157, 199),  // TextMuted
                Color.FromArgb(134, 102, 148)); // TextDim

            // 4. Emerald Obsidian (Deep Forest-Mint Glass)
            _presets["emerald"] = MakePreset(
                "emerald", "Emerald Obsidian",
                Color.FromArgb(16, 185, 129),   // #10B981
                Color.FromArgb(94, 234, 212),   // #5EEAD4
                Color.FromArgb(4, 13, 11),      // #040D0B
                Color.FromArgb(9, 28, 23),      // GlassDeepTop
                Color.FromArgb(6, 19, 16),      // GlassDeepBot
                Color.FromArgb(14, 41, 34),     // GlassCard
                Color.FromArgb(22, 61, 51),     // GlassHover
                Color.FromArgb(110, 231, 183),  // RimBase
                Color.FromArgb(176, 214, 204),  // TextSecondary
                Color.FromArgb(143, 186, 176),  // TextMuted
                Color.FromArgb(90, 134, 123));  // TextDim

            // 5. Solar Amber (Warm Obsidian-Gold Glass)
            _presets["amber"] = MakePreset(
                "amber", "Solar Amber",
                Color.FromArgb(245, 158, 11),   // #F59E0B
                Color.FromArgb(253, 224, 71),   // #FDE047
                Color.FromArgb(14, 9, 4),       // #0E0904
                Color.FromArgb(29, 19, 8),      // GlassDeepTop
                Color.FromArgb(19, 12, 5),      // GlassDeepBot
                Color.FromArgb(41, 27, 12),     // GlassCard
                Color.FromArgb(61, 40, 18),     // GlassHover
                Color.FromArgb(252, 211, 77),   // RimBase
                Color.FromArgb(222, 202, 174),  // TextSecondary
                Color.FromArgb(199, 176, 142),  // TextMuted
                Color.FromArgb(144, 120, 88));  // TextDim

            // 6. Crimson Edge (Ruby-Obsidian Glass)
            _presets["crimson"] = MakePreset(
                "crimson", "Crimson Edge",
                Color.FromArgb(244, 63, 94),    // #F43F5E
                Color.FromArgb(251, 146, 60),   // #FB923C
                Color.FromArgb(15, 5, 8),       // #0F0508
                Color.FromArgb(32, 11, 18),     // GlassDeepTop
                Color.FromArgb(21, 7, 11),      // GlassDeepBot
                Color.FromArgb(46, 17, 27),     // GlassCard
                Color.FromArgb(68, 25, 40),     // GlassHover
                Color.FromArgb(253, 164, 175),  // RimBase
                Color.FromArgb(226, 184, 194),  // TextSecondary
                Color.FromArgb(199, 150, 162),  // TextMuted
                Color.FromArgb(146, 98, 110));  // TextDim

            // 7. Platinum Silver (Minimal Monochrome Titanium Glass)
            _presets["silver"] = MakePreset(
                "silver", "Platinum Silver",
                Color.FromArgb(226, 232, 240),  // #E2E8F0
                Color.FromArgb(148, 163, 184),  // #94A3B8
                Color.FromArgb(8, 9, 12),       // #08090C
                Color.FromArgb(18, 20, 26),     // GlassDeepTop
                Color.FromArgb(12, 14, 18),     // GlassDeepBot
                Color.FromArgb(27, 30, 38),     // GlassCard
                Color.FromArgb(40, 44, 56),     // GlassHover
                Color.FromArgb(203, 213, 225),  // RimBase
                Color.FromArgb(198, 204, 214),  // TextSecondary
                Color.FromArgb(156, 163, 175),  // TextMuted
                Color.FromArgb(107, 114, 128)); // TextDim

            _current = _presets["violet"];
        }

        public static AuraThemePalette Current
        {
            get { return _current; }
        }

        public static int Version
        {
            get { return _version; }
        }

        public static string NormalizeKey(string rawKey)
        {
            if (string.IsNullOrWhiteSpace(rawKey)) return "violet";
            string k = rawKey.Trim().ToLowerInvariant();
            if (k == "platinum" || k == "minimal" || k == "setup_minimal") return "silver";
            if (k == "cyan" || k == "glacial" || k == "setup_cyan") return "ice";
            if (k == "ribbons" || k == "neon" || k == "orchid" || k == "setup_ribbons") return "magenta";
            if (k == "setup_violet" || k == "purple" || k == "default") return "violet";
            if (k == "dynamic" || k == "auto") return "dynamic";
            if (_presets.ContainsKey(k)) return k;
            return "violet";
        }

        public static string ResolveThemeKeyFromSetup(string setupId)
        {
            if (string.IsNullOrWhiteSpace(setupId)) return "violet";
            string s = setupId.Trim().ToLowerInvariant();
            if (s == "setup_ribbons") return "magenta";
            if (s == "setup_cyan") return "ice";
            if (s == "setup_minimal") return "silver";
            return "violet";
        }

        public static AuraThemePalette Apply(string themeKey, string dynamicHex)
        {
            string key = NormalizeKey(themeKey);
            AuraThemePalette next;
            if (key == "dynamic")
            {
                Color dynColor = ParseHexOrDefault(dynamicHex, Color.FromArgb(139, 92, 246));
                next = BuildDynamicPalette(dynColor);
            }
            else
            {
                AuraThemePalette preset;
                if (!_presets.TryGetValue(key, out preset)) preset = _presets["violet"];
                next = preset;
            }

            bool changed = false;
            lock (_sync)
            {
                AuraThemePalette prev = _current;
                if (prev == null ||
                    !string.Equals(prev.Key, next.Key, StringComparison.OrdinalIgnoreCase) ||
                    prev.Primary.ToArgb() != next.Primary.ToArgb() ||
                    prev.Secondary.ToArgb() != next.Secondary.ToArgb())
                {
                    _current = next;
                    _version++;
                    changed = true;
                }
            }

            if (changed)
            {
                Action handler = ThemeChanged;
                if (handler != null)
                {
                    try { handler(); } catch { }
                }
            }
            return _current;
        }

        public static Dictionary<string, object> BuildWebPayload()
        {
            AuraThemePalette p = _current;
            Dictionary<string, object> d = new Dictionary<string, object>();
            d["key"] = p.Key;
            d["name"] = p.DisplayName;
            d["primary"] = p.PrimaryHex;
            d["secondary"] = p.SecondaryHex;
            d["bgVoid"] = p.BgVoidHex;
            d["surfaceGlass"] = p.SurfaceGlassCss;
            d["surfaceTopbar"] = p.SurfaceTopbarCss;
            d["surfaceInspector"] = p.SurfaceInspectorCss;
            d["surfaceRecessed"] = p.SurfaceRecessedHex;
            d["surfaceCard"] = p.SurfaceCardCss;
            d["surfaceHover"] = p.SurfaceHoverHex;
            d["rimRgb"] = string.Format("{0}, {1}, {2}", p.RimBase.R, p.RimBase.G, p.RimBase.B);
            d["primaryRgb"] = string.Format("{0}, {1}, {2}", p.Primary.R, p.Primary.G, p.Primary.B);
            d["secondaryRgb"] = string.Format("{0}, {1}, {2}", p.Secondary.R, p.Secondary.G, p.Secondary.B);
            d["textSecondary"] = p.TextSecondaryHex;
            d["textMuted"] = p.TextMutedHex;
            return d;
        }

        private static AuraThemePalette MakePreset(
            string key, string displayName,
            Color primary, Color secondary,
            Color bgVoid, Color deepTop, Color deepBot, Color card, Color hover,
            Color rimBase, Color textSec, Color textMuted, Color textDim)
        {
            AuraThemePalette p = new AuraThemePalette();
            p.Key = key;
            p.DisplayName = displayName;
            p.Primary = primary;
            p.PrimaryHex = ToHex(primary);
            p.Secondary = secondary;
            p.SecondaryHex = ToHex(secondary);

            p.BgVoid = bgVoid;
            p.BgVoidHex = ToHex(bgVoid);

            p.GlassDeepTop = deepTop;
            p.GlassDeepBot = deepBot;
            p.GlassDeep = Color.FromArgb(238, deepBot.R, deepBot.G, deepBot.B);
            p.GlassDeepOpaque = deepBot;

            p.GlassCard = Color.FromArgb(225, card.R, card.G, card.B);
            p.GlassCardOpaque = card;

            p.GlassHover = Color.FromArgb(235, hover.R, hover.G, hover.B);
            p.GlassHoverOpaque = hover;

            p.RimBase = rimBase;
            p.Rim = Color.FromArgb(62, rimBase.R, rimBase.G, rimBase.B);
            p.RimSoft = Color.FromArgb(41, rimBase.R, rimBase.G, rimBase.B);
            Color spec = Blend(rimBase, Color.White, 0.35f);
            p.TopSpecular = Color.FromArgb(48, spec.R, spec.G, spec.B);

            p.TextPrimary = Color.FromArgb(248, 250, 252);
            p.TextSecondary = textSec;
            p.TextMuted = textMuted;
            p.TextDim = textDim;

            p.Danger = Color.FromArgb(244, 63, 94);
            p.DangerText = Color.FromArgb(251, 113, 133);

            p.SurfaceGlassCss = string.Format("rgba({0}, {1}, {2}, 0.92)", deepBot.R, deepBot.G, deepBot.B);
            p.SurfaceTopbarCss = string.Format("rgba({0}, {1}, {2}, 0.95)", deepBot.R, deepBot.G, deepBot.B);
            p.SurfaceInspectorCss = string.Format("rgba({0}, {1}, {2}, 0.94)", deepBot.R, deepBot.G, deepBot.B);
            p.SurfaceRecessedHex = ToHex(card);
            p.SurfaceCardCss = string.Format("rgba({0}, {1}, {2}, 0.92)", card.R, card.G, card.B);
            p.SurfaceHoverHex = ToHex(hover);
            p.TextSecondaryHex = ToHex(textSec);
            p.TextMutedHex = ToHex(textMuted);
            return p;
        }

        private static AuraThemePalette BuildDynamicPalette(Color rawAccent)
        {
            float h, s, l;
            RgbToHsl(rawAccent, out h, out s, out l);

            // Ensure vibrant, legible accent on dark glass (never muddy dark or blown-out white)
            float primaryL = Math.Max(0.54f, Math.Min(0.68f, l));
            float primaryS = (s < 0.14f) ? s : Math.Max(0.58f, Math.Min(0.92f, s));
            Color primary = HslToRgb(h, primaryS, primaryL);

            // Harmonious analogous secondary (+36 deg hue shift, slightly brighter)
            float h2 = (h + 36f) % 360f;
            Color secondary = HslToRgb(h2, Math.Max(0.45f, Math.Min(0.90f, primaryS)), Math.Min(0.76f, primaryL + 0.08f));

            // Deep obsidian surfaces subtly tinted by wallpaper hue
            float tintS = Math.Min(0.36f, primaryS * 0.45f);
            Color bgVoid = HslToRgb(h, tintS, 0.045f);
            Color deepBot = HslToRgb(h, tintS, 0.075f);
            Color deepTop = HslToRgb(h, tintS, 0.105f);
            Color card = HslToRgb(h, tintS, 0.135f);
            Color hover = HslToRgb(h, Math.Min(0.42f, tintS * 1.15f), 0.195f);

            Color rimBase = Blend(primary, Color.White, 0.46f);
            Color textSec = Blend(Color.FromArgb(196, 200, 214), rimBase, 0.22f);
            Color textMuted = Blend(Color.FromArgb(156, 160, 178), rimBase, 0.20f);
            Color textDim = Blend(Color.FromArgb(106, 110, 128), rimBase, 0.18f);

            return MakePreset("dynamic", "Dynamic", primary, secondary, bgVoid, deepTop, deepBot, card, hover, rimBase, textSec, textMuted, textDim);
        }

        public static Color ParseHexOrDefault(string hex, Color fallback)
        {
            if (string.IsNullOrWhiteSpace(hex)) return fallback;
            try
            {
                string h = hex.Trim();
                if (!h.StartsWith("#")) h = "#" + h;
                if (h.Length == 7)
                {
                    int r = Convert.ToInt32(h.Substring(1, 2), 16);
                    int g = Convert.ToInt32(h.Substring(3, 2), 16);
                    int b = Convert.ToInt32(h.Substring(5, 2), 16);
                    return Color.FromArgb(255, r, g, b);
                }
            }
            catch { }
            return fallback;
        }

        public static string ToHex(Color c)
        {
            return string.Format("#{0:X2}{1:X2}{2:X2}", c.R, c.G, c.B);
        }

        public static Color Blend(Color a, Color b, float t)
        {
            if (t <= 0f) return a;
            if (t >= 1f) return b;
            int r = (int)Math.Round(a.R + (b.R - a.R) * t);
            int g = (int)Math.Round(a.G + (b.G - a.G) * t);
            int bl = (int)Math.Round(a.B + (b.B - a.B) * t);
            return Color.FromArgb(255, Math.Max(0, Math.Min(255, r)), Math.Max(0, Math.Min(255, g)), Math.Max(0, Math.Min(255, bl)));
        }

        private static void RgbToHsl(Color c, out float h, out float s, out float l)
        {
            float r = c.R / 255f;
            float g = c.G / 255f;
            float b = c.B / 255f;
            float max = Math.Max(r, Math.Max(g, b));
            float min = Math.Min(r, Math.Min(g, b));
            l = (max + min) * 0.5f;
            if (Math.Abs(max - min) < 0.0001f)
            {
                h = 0f;
                s = 0f;
                return;
            }
            float d = max - min;
            s = (l > 0.5f) ? d / (2f - max - min) : d / (max + min);
            if (max == r) h = ((g - b) / d) + (g < b ? 6f : 0f);
            else if (max == g) h = ((b - r) / d) + 2f;
            else h = ((r - g) / d) + 4f;
            h *= 60f;
        }

        private static Color HslToRgb(float h, float s, float l)
        {
            h = ((h % 360f) + 360f) % 360f;
            if (s <= 0.0001f)
            {
                int v = Math.Max(0, Math.Min(255, (int)Math.Round(l * 255f)));
                return Color.FromArgb(255, v, v, v);
            }
            float q = (l < 0.5f) ? (l * (1f + s)) : (l + s - l * s);
            float p = 2f * l - q;
            float hk = h / 360f;
            float r = HueToRgb(p, q, hk + 1f / 3f);
            float g = HueToRgb(p, q, hk);
            float b = HueToRgb(p, q, hk - 1f / 3f);
            return Color.FromArgb(
                255,
                Math.Max(0, Math.Min(255, (int)Math.Round(r * 255f))),
                Math.Max(0, Math.Min(255, (int)Math.Round(g * 255f))),
                Math.Max(0, Math.Min(255, (int)Math.Round(b * 255f))));
        }

        private static float HueToRgb(float p, float q, float t)
        {
            if (t < 0f) t += 1f;
            if (t > 1f) t -= 1f;
            if (t < 1f / 6f) return p + (q - p) * 6f * t;
            if (t < 0.5f) return q;
            if (t < 2f / 3f) return p + (q - p) * (2f / 3f - t) * 6f;
            return p;
        }
    }
}
