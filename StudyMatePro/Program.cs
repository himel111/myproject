using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using StudyMatePro.Core;
using StudyMatePro.UI;
using AppUI = StudyMatePro.UI.UI;

namespace StudyMatePro
{
    // ─────────────────────────────────────────────────────────────
    //  WelcomeWindow — frameless gradient splash (780 × 500)
    // ─────────────────────────────────────────────────────────────
    public class WelcomeWindow : Window
    {
        public WelcomeWindow()
        {
            Width = 780;
            Height = 500;
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            FontFamily = AppUI.AppFont;

            var gradient = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(1, 1)
            };
            gradient.GradientStops.Add(new GradientStop(Theme.C("#064e3b"), 0.0));
            gradient.GradientStops.Add(new GradientStop(Theme.C("#059669"), 0.55));
            gradient.GradientStops.Add(new GradientStop(Theme.C("#0d9488"), 1.0));

            TextBlock Centered(string text, double size, bool bold, string color, double spacing = 0)
            {
                var tb = new TextBlock
                {
                    Text = text,
                    FontSize = size,
                    FontFamily = AppUI.EmojiFont,
                    FontWeight = bold ? FontWeights.Bold : FontWeights.Normal,
                    Foreground = Theme.B(color),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    TextAlignment = TextAlignment.Center
                };
                if (spacing > 0) tb.Margin = new Thickness(0, spacing, 0, 0);
                return tb;
            }

            var startLbl = new TextBlock
            {
                Text = "🚀  Start App",
                FontSize = 16,
                FontFamily = AppUI.EmojiFont,
                FontWeight = FontWeights.Bold,
                Foreground = Theme.B(Theme.Green700),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            var startBtn = new Border
            {
                Width = 220,
                Height = 52,
                CornerRadius = new CornerRadius(26),
                Background = Brushes.White,
                Cursor = Cursors.Hand,
                Margin = new Thickness(0, 32, 0, 0),
                HorizontalAlignment = HorizontalAlignment.Center,
                Child = startLbl
            };
            startBtn.MouseLeftButtonDown += (s, e) => e.Handled = true;
            startBtn.MouseEnter += (s, e) => startBtn.Background = Theme.B("#ecfdf5");
            startBtn.MouseLeave += (s, e) => startBtn.Background = Brushes.White;
            startBtn.MouseLeftButtonUp += (s, e) =>
            {
                e.Handled = true;
                var main = new MainWindow();
                Application.Current.MainWindow = main;
                Application.Current.ShutdownMode = ShutdownMode.OnMainWindowClose;
                main.Show();
                Close();
            };

            var closeLbl = new TextBlock
            {
                Text = "✕",
                FontSize = 14,
                Foreground = Theme.B("#a7f3d0"),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            var closeBtn = new Border
            {
                Width = 30, Height = 30,
                CornerRadius = new CornerRadius(15),
                Background = Brushes.Transparent,
                Cursor = Cursors.Hand,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 14, 14, 0),
                Child = closeLbl
            };
            closeBtn.MouseLeftButtonDown += (s, e) => e.Handled = true;
            closeBtn.MouseEnter += (s, e) => closeBtn.Background = Theme.B("#065f46");
            closeBtn.MouseLeave += (s, e) => closeBtn.Background = Brushes.Transparent;
            closeBtn.MouseLeftButtonUp += (s, e) => { e.Handled = true; Application.Current.Shutdown(); };

            var stack = new StackPanel
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                MaxWidth = 480
            };
            stack.Children.Add(Centered("🎓", 72, false, "#ffffff"));
            stack.Children.Add(Centered("StudyMate Pro", 42, true, "#ffffff", 6));
            stack.Children.Add(Centered("S T U D E N T   P R O D U C T I V I T Y   H U B", 13, false, "#bff5e3", 10));
            stack.Children.Add(Centered("Tasks · Notes · Class Routine · Calendar · Daily Habits — বাংলা supported", 12, false, "#a7f3d0", 16));
            stack.Children.Add(startBtn);
            stack.Children.Add(Centered("v2.0.0 — C# / .NET 8 / WPF edition", 10, false, "#86efac", 16));

            var rootGrid = new Grid();
            rootGrid.Children.Add(stack);
            rootGrid.Children.Add(closeBtn);

            Content = new Border
            {
                Background = gradient,
                CornerRadius = new CornerRadius(18),
                Child = rootGrid
            };

            MouseLeftButtonDown += (s, e) => { try { DragMove(); } catch { } };
            PreviewKeyDown += (s, e) => { if (e.Key == Key.Escape) Application.Current.Shutdown(); };
        }
    }

    // ─────────────────────────────────────────────────────────────
    //  Entry point
    // ─────────────────────────────────────────────────────────────
    public static class Program
    {
        [STAThread]
        public static void Main()
        {
            try
            {
                Db.Load();

                var app = new Application
                {
                    ShutdownMode = ShutdownMode.OnExplicitShutdown
                };
                app.DispatcherUnhandledException += (s, e) =>
                {
                    Db.LogError("UnhandledException", e.Exception);
                    MessageBox.Show("An unexpected error occurred. Details were written to studymate.log.\n\n" +
                                    e.Exception.Message, "StudyMate Pro", MessageBoxButton.OK, MessageBoxImage.Warning);
                    e.Handled = true;
                };

                app.Run(new WelcomeWindow());
            }
            catch (Exception ex)
            {
                Db.LogError("Main", ex);
                MessageBox.Show("StudyMate Pro failed to start. See studymate.log for details.\n\n" + ex.Message,
                                "StudyMate Pro", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
