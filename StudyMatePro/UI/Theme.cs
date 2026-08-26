using System.Windows.Media;

namespace StudyMatePro.UI
{
    // ─────────────────────────────────────────────────────────────
    //  Theme — design tokens from the UI/UX documentation.
    //  Light + Dark palettes; UI components re-style on switch.
    // ─────────────────────────────────────────────────────────────
    public static class Theme
    {
        public static bool Dark;

        // ── Brand greens ─────────────────────────────────────────
        public const string Green50  = "#ecfdf5";
        public const string Green100 = "#d1fae5";
        public const string Green200 = "#6ee7b7";
        public const string Green600 = "#059669";
        public const string Green700 = "#047857";
        public const string Green800 = "#065f46";
        public const string Green900 = "#064e3b";

        // ── Semantic ─────────────────────────────────────────────
        public const string Blue      = "#3b82f6";
        public const string BlueHover = "#2563eb";
        public const string BlueDeep  = "#1e40af";
        public const string Danger      = "#ef4444";
        public const string DangerHover = "#dc2626";
        public const string Warning     = "#d97706";

        // ── Neutrals (light / dark) ──────────────────────────────
        public static string PageBg    => Dark ? "#0f172a" : "#f8fafc";
        public static string Surface   => Dark ? "#1e293b" : "#ffffff";
        public static string Surface2  => Dark ? "#334155" : "#f3f4f6";
        public static string InputBg   => Dark ? "#0f172a" : "#f9fafb";
        public static string Border    => Dark ? "#334155" : "#e5e7eb";
        public static string TextMain  => Dark ? "#f1f5f9" : "#111827";
        public static string TextSub   => Dark ? "#94a3b8" : "#6b7280";
        public static string TextMuted => Dark ? "#64748b" : "#9ca3af";
        public static string HoverFill => Dark ? "#334155" : "#f3f4f6";
        public static string CardHoverBorder => Green200;

        // Priority chips: (bg, fg, border)
        public static (string bg, string fg, string bd) PriorityColors(string p) => p switch
        {
            "high"   => ("#fef2f2", "#b91c1c", "#fca5a5"),
            "medium" => ("#fffbeb", "#92400e", "#fcd34d"),
            _        => ("#ecfdf5", "#065f46", "#6ee7b7"),
        };

        public static string PriorityIcon(string p) => p switch
        {
            "high" => "🔴", "medium" => "🟡", _ => "🟢"
        };

        public static string PriorityDot(string p) => p switch
        {
            "high" => "#ef4444", "medium" => "#f59e0b", _ => "#22c55e"
        };

        // ── Hex → Brush ──────────────────────────────────────────
        private static readonly Dictionary<string, SolidColorBrush> Cache = new();

        public static SolidColorBrush B(string hex)
        {
            if (Cache.TryGetValue(hex, out var cached)) return cached;
            var brush = new SolidColorBrush(C(hex));
            brush.Freeze();
            Cache[hex] = brush;
            return brush;
        }

        public static Color C(string hex)
        {
            string h = (hex ?? "").TrimStart('#');
            try
            {
                if (h.Length == 8)
                    return Color.FromArgb(
                        Convert.ToByte(h.Substring(0, 2), 16),
                        Convert.ToByte(h.Substring(2, 2), 16),
                        Convert.ToByte(h.Substring(4, 2), 16),
                        Convert.ToByte(h.Substring(6, 2), 16));
                if (h.Length == 6)
                    return Color.FromRgb(
                        Convert.ToByte(h.Substring(0, 2), 16),
                        Convert.ToByte(h.Substring(2, 2), 16),
                        Convert.ToByte(h.Substring(4, 2), 16));
            }
            catch { }
            return Color.FromRgb(0x11, 0x18, 0x27);
        }
    }
}
