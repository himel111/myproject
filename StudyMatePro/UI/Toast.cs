using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Threading;

namespace StudyMatePro.UI
{
    // ─────────────────────────────────────────────────────────────
    //  Toast — bottom-right floating notifications, stacked queue.
    //  Host panel is provided by MainWindow (overlay layer).
    // ─────────────────────────────────────────────────────────────
    public static class Toast
    {
        public static StackPanel Host;   // set by MainWindow

        private static (string bg, string fg, string bd, string icon) Style(string kind) => kind switch
        {
            "success" => ("#ecfdf5", "#059669", "#d1fae5", "✅"),
            "error"   => ("#fef2f2", "#dc2626", "#fca5a5", "❌"),
            "warning" => ("#fffbeb", "#d97706", "#fcd34d", "⚠️"),
            _         => ("#eff6ff", "#2563eb", "#bfdbfe", "ℹ️"),
        };

        public static void Show(string message, string kind = "info", int ms = 3000)
        {
            if (Host == null) return;
            var (bg, fg, bd, icon) = Style(kind);

            var card = new Border
            {
                Background = Theme.B(bg),
                BorderBrush = Theme.B(bd),
                BorderThickness = new Thickness(1.5),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(14, 10, 14, 10),
                Margin = new Thickness(0, 8, 0, 0),
                MinWidth = 240,
                HorizontalAlignment = HorizontalAlignment.Right,
                Effect = new DropShadowEffect { BlurRadius = 16, ShadowDepth = 3, Opacity = 0.25, Color = Colors.Black },
                Child = UI.HBox(8,
                    UI.Text(icon, 14, false, fg, emoji: true),
                    UI.Text(message, 12.5, true, fg, emoji: true))
            };

            Host.Children.Add(card);
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms) };
            timer.Tick += (s, e) =>
            {
                timer.Stop();
                Host.Children.Remove(card);
            };
            timer.Start();
        }

        /// <summary>Dark toast with an ↩ Undo button, 5 s auto-dismiss.</summary>
        public static void ShowUndo(string message, Action onUndo, int ms = 5000)
        {
            if (Host == null) return;

            Border card = null;
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms) };
            void Dismiss()
            {
                timer.Stop();
                if (card != null) Host.Children.Remove(card);
            }

            var undoBtn = UI.Btn("↩ Undo", () => { Dismiss(); onUndo?.Invoke(); },
                                 Theme.Green600, Theme.Green700, "#ffffff", 30, 12, true, 7, 12);
            var closeBtn = UI.Btn("✕", Dismiss, "#00000000", "#334155", "#94a3b8", 26, 12, true, 6, 8);

            card = new Border
            {
                Background = Theme.B("#1e293b"),
                BorderBrush = Theme.B("#334155"),
                BorderThickness = new Thickness(1.5),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(14, 10, 10, 10),
                Margin = new Thickness(0, 8, 0, 0),
                HorizontalAlignment = HorizontalAlignment.Right,
                Effect = new DropShadowEffect { BlurRadius = 16, ShadowDepth = 3, Opacity = 0.3, Color = Colors.Black },
                Child = UI.HBox(10,
                    UI.Text("🎉", 14, false, "#f1f5f9", emoji: true),
                    UI.Text(message, 12.5, true, "#f1f5f9", emoji: true),
                    undoBtn, closeBtn)
            };

            Host.Children.Add(card);
            timer.Tick += (s, e) => Dismiss();
            timer.Start();
        }
    }

    // ─────────────────────────────────────────────────────────────
    //  ModalWindow — frameless rounded dialog card with shadow.
    // ─────────────────────────────────────────────────────────────
    public class ModalWindow : Window
    {
        protected Border Card;
        protected StackPanel Body;

        public ModalWindow(string icon, string title, string subtitle, double width)
        {
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ShowInTaskbar = false;
            SizeToContent = SizeToContent.Height;
            Width = width + 48;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            FontFamily = UI.AppFont;

            var closeBtn = UI.Btn("✕", () => Close(), Theme.Surface2,
                                  Theme.Dark ? "#475569" : "#e5e7eb", Theme.TextSub,
                                  30, 13, true, 15, 0);
            closeBtn.Width = 30;

            var headGrid = UI.MakeGrid(cols: "auto,*,auto");
            headGrid.Children.Add(UI.At(UI.Text(icon, 22, false, Theme.TextMain, emoji: true), 0, 0));
            var titleCol = UI.VBox(2,
                UI.Text(title, 17, true, Theme.TextMain, emoji: true),
                UI.Text(subtitle, 11, false, Theme.TextSub));
            titleCol.Margin = new Thickness(10, 0, 10, 0);
            headGrid.Children.Add(UI.At(titleCol, 0, 1));
            headGrid.Children.Add(UI.At(closeBtn, 0, 2));
            headGrid.Background = Brushes.Transparent;   // hit-testable drag zone
            headGrid.MouseLeftButtonDown += (s, e) => { try { DragMove(); } catch { } };

            Body = new StackPanel { Orientation = Orientation.Vertical };

            var content = UI.VBox(0, headGrid, UI.Spacer(12), UI.HLine(), UI.Spacer(14), Body);

            Card = new Border
            {
                Background = Theme.B(Theme.Surface),
                BorderBrush = Theme.B(Theme.Border),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(26, 22, 26, 22),
                Margin = new Thickness(24),
                Width = width,
                Effect = new DropShadowEffect { BlurRadius = 40, ShadowDepth = 12, Opacity = 0.35, Color = Colors.Black },
                Child = content
            };

            Content = Card;

            PreviewKeyDown += (s, e) => { if (e.Key == Key.Escape) Close(); };

        }
    }

    // ─────────────────────────────────────────────────────────────
    //  ConfirmDialog — Ask / Error / Info popups.
    // ─────────────────────────────────────────────────────────────
    public class ConfirmDialog : ModalWindow
    {
        public bool Result;

        private ConfirmDialog(string icon, string title, string message,
                              string confirmText, bool danger, bool showCancel)
            : base(icon, title, "", 380)
        {
            Body.Children.Add(UI.Text(message, 13, false, Theme.TextSub, wrap: true));
            Body.Children.Add(UI.Spacer(18));

            var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            if (showCancel)
            {
                var cancel = UI.GhostBtn("Cancel", () => { Result = false; Close(); }, 38, 13, 18);
                cancel.Margin = new Thickness(0, 0, 8, 0);
                buttons.Children.Add(cancel);
            }
            var ok = danger
                ? UI.DangerBtn(confirmText, () => { Result = true; Close(); }, 38, 13, 20)
                : UI.PrimaryBtn(confirmText, () => { Result = true; Close(); }, 38, 13, 20);
            buttons.Children.Add(ok);
            Body.Children.Add(buttons);
        }

        public static bool AskDelete(Window owner, string what = "this item")
        {
            var d = new ConfirmDialog("🗑️", "Delete?", $"Are you sure you want to delete {what}? This cannot be undone.",
                                      "Delete", true, true) { Owner = owner };
            d.ShowDialog();
            return d.Result;
        }

        public static bool Ask(Window owner, string title, string message, string confirmText = "Confirm")
        {
            var d = new ConfirmDialog("❓", title, message, confirmText, false, true) { Owner = owner };
            d.ShowDialog();
            return d.Result;
        }

        public static void Error(Window owner, string message)
        {
            var d = new ConfirmDialog("⚠️", "Oops", message, "OK", false, false) { Owner = owner };
            d.ShowDialog();
        }

        public static void Info(Window owner, string title, string message)
        {
            var d = new ConfirmDialog("ℹ️", title, message, "OK", false, false) { Owner = owner };
            d.ShowDialog();
        }
    }
}
