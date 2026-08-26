using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using StudyMatePro.Core;

namespace StudyMatePro.UI
{
    // ─────────────────────────────────────────────────────────────
    //  MainWindow — assembles TopBar, AlertBanner, Sidebar,
    //  MainView (6 pages) and WeekPanel. Owns shortcuts, the
    //  class-reminder timer, and Bus subscriptions.
    // ─────────────────────────────────────────────────────────────
    public class MainWindow : Window
    {
        public static MainWindow Instance { get; private set; }

        public string CurrentTab { get; private set; } = "tasks";
        public string CurrentFilter { get; private set; } = "all";

        private TopBar _topbar;
        private AlertBanner _banner;
        private Sidebar _sidebar;
        private WeekPanel _week;
        private Border _mainArea;
        private readonly Dictionary<string, AppPage> _pages = new();
        private readonly HashSet<string> _remindedKeys = new();
        private DispatcherTimer _reminderTimer;

        public MainWindow()
        {
            Instance = this;

            Title = "StudyMate Pro";
            MinWidth = 1100;
            MinHeight = 680;
            Width = 1300;
            Height = 800;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            FontFamily = UI.AppFont;
            FontSize = SettingsService.FontSize;

            Theme.Dark = SettingsService.Theme == "dark";

            _pages["tasks"] = new TasksPage();
            _pages["notes"] = new NotesPage();
            _pages["classes"] = new ClassesPage();
            _pages["calendar"] = new CalendarPage();
            _pages["routines"] = new RoutinesPage();
            _pages["settings"] = new SettingsPage();

            BuildLayout();
            WireBus();
            WireShortcuts();
            StartReminderTimer();

            SwitchTab("tasks");
        }

        private void BuildLayout()
        {
            _topbar = new TopBar();
            _banner = new AlertBanner();
            _sidebar = new Sidebar();
            _week = new WeekPanel();
            _mainArea = new Border();

            var content = UI.MakeGrid(cols: "auto,*,auto");
            content.Children.Add(UI.At(_sidebar, 0, 0));
            content.Children.Add(UI.At(_mainArea, 0, 1));
            content.Children.Add(UI.At(_week, 0, 2));

            var mainGrid = UI.MakeGrid(rows: "auto,auto,*");
            mainGrid.Children.Add(UI.At(_topbar, 0, 0));
            mainGrid.Children.Add(UI.At(_banner, 1, 0));
            mainGrid.Children.Add(UI.At(content, 2, 0));

            // toast overlay (bottom-right)
            var toastHost = new StackPanel
            {
                Orientation = Orientation.Vertical,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, 0, 28, 28)
            };
            Toast.Host = toastHost;

            var root = new Grid();
            root.Children.Add(mainGrid);
            root.Children.Add(toastHost);

            Content = root;
            ApplyWindowTheme();
        }

        private void ApplyWindowTheme()
        {
            Background = Theme.B(Theme.PageBg);
            _mainArea.Background = Theme.B(Theme.PageBg);
        }

        // ── Tabs & filters ───────────────────────────────────────
        public void SwitchTab(string tab)
        {
            if (!_pages.ContainsKey(tab)) return;
            CurrentTab = tab;
            var page = _pages[tab];
            page.Reload();
            _mainArea.Child = page;
            _sidebar.Reload();   // keep nav/filter highlight in sync
        }

        public void SetFilter(string filter)
        {
            CurrentFilter = filter;
            SwitchTab("tasks");
        }

        public void OpenTaskDialog(string presetDate = null)
        {
            new TaskDialog(null, presetDate) { Owner = this }.ShowDialog();
        }

        public void RefreshEverything()
        {
            ApplyWindowTheme();
            _topbar.Reload();
            _banner.Reload();
            _sidebar.Reload();
            _week.Reload();
            _pages[CurrentTab].Reload();
        }

        // ── Event bus ────────────────────────────────────────────
        private void WireBus()
        {
            Bus.TaskChanged += RefreshEverything;
            Bus.NoteChanged += RefreshEverything;
            Bus.RoutineChanged += RefreshEverything;
            Bus.ClassChanged += RefreshEverything;
            Bus.ProfileChanged += RefreshEverything;
            Bus.ThemeChanged += theme =>
            {
                Theme.Dark = theme == "dark";
                RefreshEverything();
                Toast.Show(Theme.Dark ? "🌙 Dark mode activated" : "☀️ Light mode activated", "info", 2000);
            };
            Bus.FontChanged += size =>
            {
                FontSize = size;
                RefreshEverything();
            };
        }

        // ── Keyboard shortcuts ───────────────────────────────────
        private void WireShortcuts()
        {
            PreviewKeyDown += (s, e) =>
            {
                bool ctrl = (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control;
                bool shift = (Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift;
                if (!ctrl) return;

                switch (e.Key)
                {
                    case Key.N when shift:
                        SwitchTab("notes");
                        new NoteDialog { Owner = this }.ShowDialog();
                        e.Handled = true;
                        break;
                    case Key.N:
                        OpenTaskDialog();
                        e.Handled = true;
                        break;
                    case Key.D:
                        SettingsService.Theme = Theme.Dark ? "light" : "dark";
                        e.Handled = true;
                        break;
                    case Key.D1: SwitchTab("tasks"); e.Handled = true; break;
                    case Key.D2: SwitchTab("classes"); e.Handled = true; break;
                    case Key.D3: SwitchTab("notes"); e.Handled = true; break;
                    case Key.D4: SwitchTab("calendar"); e.Handled = true; break;
                    case Key.D5: SwitchTab("settings"); e.Handled = true; break;
                }
            };
        }

        // ── Class reminders (60 s tick) ──────────────────────────
        private void StartReminderTimer()
        {
            _reminderTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(60) };
            _reminderTimer.Tick += (s, e) =>
            {
                if (!SettingsService.NotificationsEnabled) return;
                foreach (var (name, minutes, id) in ClassService.CheckReminders())
                {
                    string key = $"{id}_{DateTime.Today:yyyyMMdd}";
                    if (_remindedKeys.Contains(key)) continue;
                    _remindedKeys.Add(key);
                    Toast.Show($"🔔 \"{name}\" starts in {minutes} min!", "warning", 7000);
                }
            };
            _reminderTimer.Start();
        }
    }
}
