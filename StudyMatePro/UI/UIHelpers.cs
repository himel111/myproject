using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace StudyMatePro.UI
{
    // ─────────────────────────────────────────────────────────────
    //  UI — factory helpers. All buttons are custom Borders so the
    //  design system (radius, hover, colors) is fully controlled.
    // ─────────────────────────────────────────────────────────────
    public static class UI
    {
        public static readonly FontFamily AppFont =
            new FontFamily("Segoe UI, Nirmala UI, Noto Sans Bengali, Arial");

        public static readonly FontFamily EmojiFont =
            new FontFamily("Segoe UI Emoji, Segoe UI Symbol, Segoe UI");

        // ── Text ─────────────────────────────────────────────────
        public static TextBlock Text(string s, double size = 13, bool bold = false,
                                     string color = null, bool wrap = false, bool emoji = false)
        {
            var tb = new TextBlock
            {
                Text = s,
                FontSize = size,
                FontFamily = emoji ? EmojiFont : AppFont,
                FontWeight = bold ? FontWeights.Bold : FontWeights.Normal,
                Foreground = Theme.B(color ?? Theme.TextMain),
                VerticalAlignment = VerticalAlignment.Center
            };
            if (wrap) tb.TextWrapping = TextWrapping.Wrap;
            else tb.TextTrimming = TextTrimming.CharacterEllipsis;
            return tb;
        }

        public static TextBlock SectionLabel(string s) => new TextBlock
        {
            Text = s.ToUpperInvariant(),
            FontSize = 9.5,
            FontFamily = AppFont,
            FontWeight = FontWeights.Bold,
            Foreground = Theme.B(Theme.TextSub),
            Margin = new Thickness(2, 0, 0, 6)
        };

        // ── Buttons (custom Border-based) ────────────────────────
        public static Border Btn(string text, Action onClick,
                                 string bg, string hoverBg, string fg,
                                 double height = 36, double fontSize = 13, bool bold = true,
                                 double radius = 8, double padX = 16,
                                 string borderColor = null, string hoverFg = null,
                                 string tooltip = null)
        {
            var label = Text(text, fontSize, bold, fg, emoji: true);
            label.HorizontalAlignment = HorizontalAlignment.Center;

            var b = new Border
            {
                Background = Theme.B(bg),
                CornerRadius = new CornerRadius(radius),
                Height = height,
                Padding = new Thickness(padX, 0, padX, 0),
                Child = label,
                Cursor = Cursors.Hand,
                VerticalAlignment = VerticalAlignment.Center,
                SnapsToDevicePixels = true
            };
            if (borderColor != null)
                { b.BorderBrush = Theme.B(borderColor); b.BorderThickness = new Thickness(1.5); }
            if (tooltip != null) b.ToolTip = tooltip;

            b.MouseEnter += (s, e) =>
            {
                b.Background = Theme.B(hoverBg);
                if (hoverFg != null) label.Foreground = Theme.B(hoverFg);
            };
            b.MouseLeave += (s, e) =>
            {
                b.Background = Theme.B(bg);
                if (hoverFg != null) label.Foreground = Theme.B(fg);
            };
            b.MouseLeftButtonDown += (s, e) => e.Handled = true;   // keep DragMove from stealing the click
            b.MouseLeftButtonUp += (s, e) => { e.Handled = true; onClick?.Invoke(); };
            return b;
        }

        public static Border PrimaryBtn(string text, Action onClick, double h = 36, double fs = 13, double padX = 16)
            => Btn(text, onClick, Theme.Green600, Theme.Green700, "#ffffff", h, fs, true, 8, padX);

        public static Border BlueBtn(string text, Action onClick, double h = 34, double fs = 13, double padX = 14)
            => Btn(text, onClick, Theme.Blue, Theme.BlueHover, "#ffffff", h, fs, true, 8, padX);

        public static Border DangerBtn(string text, Action onClick, double h = 36, double fs = 13, double padX = 14)
            => Btn(text, onClick, Theme.Danger, Theme.DangerHover, "#ffffff", h, fs, true, 8, padX);

        public static Border GhostBtn(string text, Action onClick, double h = 36, double fs = 13, double padX = 14)
            => Btn(text, onClick, Theme.Surface, Theme.HoverFill, Dark() ? "#e2e8f0" : "#374151",
                   h, fs, false, 8, padX, Theme.Border);

        public static Border IconBtn(string emoji, Action onClick, double size = 28,
                                     string tooltip = null, double fontSize = 13)
        {
            var b = Btn(emoji, onClick, "#00000000", Theme.HoverFill, Theme.TextMain,
                        size, fontSize, false, 6, 0, tooltip: tooltip);
            b.Width = size;
            return b;
        }

        private static bool Dark() => Theme.Dark;

        // ── Containers ───────────────────────────────────────────
        public static Border Card(UIElement child, string bg = null, string border = null,
                                  double radius = 10, Thickness? padding = null)
        {
            return new Border
            {
                Background = Theme.B(bg ?? Theme.Surface),
                BorderBrush = Theme.B(border ?? Theme.Border),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(radius),
                Padding = padding ?? new Thickness(14, 12, 14, 12),
                Child = child,
                SnapsToDevicePixels = true
            };
        }

        public static StackPanel VBox(double spacing, params UIElement[] children)
        {
            var p = new StackPanel { Orientation = Orientation.Vertical };
            AddWithSpacing(p, spacing, false, children);
            return p;
        }

        public static StackPanel HBox(double spacing, params UIElement[] children)
        {
            var p = new StackPanel { Orientation = Orientation.Horizontal };
            AddWithSpacing(p, spacing, true, children);
            return p;
        }

        private static void AddWithSpacing(StackPanel p, double spacing, bool horizontal, UIElement[] children)
        {
            for (int i = 0; i < children.Length; i++)
            {
                var c = children[i];
                if (c == null) continue;
                if (spacing > 0 && i < children.Length - 1 && c is FrameworkElement fe)
                {
                    var m = fe.Margin;
                    fe.Margin = horizontal
                        ? new Thickness(m.Left, m.Top, m.Right + spacing, m.Bottom)
                        : new Thickness(m.Left, m.Top, m.Right, m.Bottom + spacing);
                }
                p.Children.Add(c);
            }
        }

        /// <summary>Grid from "56,38,*" style specs. "*", "2*", "auto" or pixel numbers.</summary>
        public static Grid MakeGrid(string rows = null, string cols = null)
        {
            var g = new Grid();
            if (rows != null)
                foreach (var r in rows.Split(','))
                    g.RowDefinitions.Add(new RowDefinition { Height = ParseLen(r) });
            if (cols != null)
                foreach (var c in cols.Split(','))
                    g.ColumnDefinitions.Add(new ColumnDefinition { Width = ParseLen(c) });
            return g;
        }

        public static GridLength ParseLen(string s)
        {
            s = s.Trim();
            if (s.Equals("auto", StringComparison.OrdinalIgnoreCase)) return GridLength.Auto;
            if (s.EndsWith("*"))
            {
                string num = s.Substring(0, s.Length - 1);
                double f = num.Length == 0 ? 1 : double.Parse(num, System.Globalization.CultureInfo.InvariantCulture);
                return new GridLength(f, GridUnitType.Star);
            }
            return new GridLength(double.Parse(s, System.Globalization.CultureInfo.InvariantCulture));
        }

        public static T At<T>(T el, int row, int col, int rowSpan = 1, int colSpan = 1) where T : UIElement
        {
            Grid.SetRow(el, row);
            Grid.SetColumn(el, col);
            if (rowSpan > 1) Grid.SetRowSpan(el, rowSpan);
            if (colSpan > 1) Grid.SetColumnSpan(el, colSpan);
            return el;
        }

        public static ScrollViewer Scroll(UIElement content, bool horizontal = false)
        {
            return new ScrollViewer
            {
                Content = content,
                VerticalScrollBarVisibility = horizontal ? ScrollBarVisibility.Disabled : ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = horizontal ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled
            };
        }

        // ── Small pieces ─────────────────────────────────────────
        public static Border Dot(string hex, double size = 8) => new Border
        {
            Width = size,
            Height = size,
            CornerRadius = new CornerRadius(size / 2),
            Background = Theme.B(hex),
            VerticalAlignment = VerticalAlignment.Center
        };

        public static Border HLine() => new Border
        {
            Height = 1,
            Background = Theme.B(Theme.Border),
            HorizontalAlignment = HorizontalAlignment.Stretch
        };

        public static FrameworkElement Spacer(double h) => new Border { Height = h, Background = Brushes.Transparent };

        public static Border Badge(string text, string bg, string fg, string border = null,
                                   double fontSize = 10, double radius = 10)
        {
            var b = new Border
            {
                Background = Theme.B(bg),
                CornerRadius = new CornerRadius(radius),
                Padding = new Thickness(9, 2, 9, 2),
                VerticalAlignment = VerticalAlignment.Center,
                Child = Text(text, fontSize, true, fg, emoji: true)
            };
            if (border != null)
            {
                b.BorderBrush = Theme.B(border);
                b.BorderThickness = new Thickness(1);
            }
            return b;
        }

        public static Border PriorityBadge(string priority)
        {
            var (bg, fg, bd) = Theme.PriorityColors(priority);
            string label = char.ToUpperInvariant(priority[0]) + priority.Substring(1);
            return Badge($"{Theme.PriorityIcon(priority)} {label}", bg, fg, bd);
        }

        /// <summary>Horizontal progress bar (Grid star trick — no measuring code needed).</summary>
        public static Grid Progress(int pct, double height = 6, string fill = null, string track = null)
        {
            pct = Math.Max(0, Math.Min(100, pct));
            var g = new Grid { Height = height };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(pct, 0), GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(100 - pct, 0), GridUnitType.Star) });

            var trackBorder = new Border
            {
                Background = Theme.B(track ?? (Theme.Dark ? "#334155" : "#e5e7eb")),
                CornerRadius = new CornerRadius(height / 2)
            };
            Grid.SetColumnSpan(trackBorder, 2);
            g.Children.Add(trackBorder);

            if (pct > 0)
            {
                var fillBorder = new Border
                {
                    Background = Theme.B(fill ?? Theme.Green600),
                    CornerRadius = new CornerRadius(height / 2)
                };
                Grid.SetColumn(fillBorder, 0);
                g.Children.Add(fillBorder);
            }
            return g;
        }

        // ── Inputs ───────────────────────────────────────────────
        public static TextBox Input(double height = 38, double fontSize = 13, bool multiline = false)
        {
            var tb = new TextBox
            {
                FontSize = fontSize,
                FontFamily = AppFont,
                Background = Theme.B(Theme.InputBg),
                Foreground = Theme.B(Theme.TextMain),
                BorderBrush = Theme.B(Theme.Border),
                BorderThickness = new Thickness(1.5),
                Padding = new Thickness(10, 0, 10, 0),
                VerticalContentAlignment = VerticalAlignment.Center,
                CaretBrush = Theme.B(Theme.TextMain)
            };
            if (multiline)
            {
                tb.AcceptsReturn = true;
                tb.TextWrapping = TextWrapping.Wrap;
                tb.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
                tb.VerticalContentAlignment = VerticalAlignment.Top;
                tb.Padding = new Thickness(10, 8, 10, 8);
                tb.Height = height;
            }
            else
            {
                tb.Height = height;
            }
            tb.GotKeyboardFocus += (s, e) => tb.BorderBrush = Theme.B(Theme.Green600);
            tb.LostKeyboardFocus += (s, e) => tb.BorderBrush = Theme.B(Theme.Border);
            return tb;
        }

        public static ComboBox Combo(double height = 38, params string[] items)
        {
            var cb = new ComboBox
            {
                Height = height,
                FontSize = 13,
                FontFamily = EmojiFont,
                VerticalContentAlignment = VerticalAlignment.Center,
                Padding = new Thickness(8, 0, 8, 0)
            };
            foreach (var it in items) cb.Items.Add(it);
            if (cb.Items.Count > 0) cb.SelectedIndex = 0;
            return cb;
        }

        public static StackPanel Field(string label, UIElement input)
        {
            var lbl = new TextBlock
            {
                Text = label.ToUpperInvariant(),
                FontSize = 10,
                FontFamily = AppFont,
                FontWeight = FontWeights.Bold,
                Foreground = Theme.B(Theme.TextSub),
                Margin = new Thickness(1, 0, 0, 5)
            };
            return VBox(0, lbl, input);
        }
    }
}
