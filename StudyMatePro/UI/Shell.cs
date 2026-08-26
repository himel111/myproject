using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using StudyMatePro.Core;

namespace StudyMatePro.UI
{
    // ─────────────────────────────────────────────────────────────
    //  TopBar — logo · greeting · date pill · score · actions
    // ─────────────────────────────────────────────────────────────
    public class TopBar : Border
    {
        public TopBar()
        {
            Height = 56;
            Reload();
        }

        public void Reload()
        {
            Background = Theme.B(Theme.Surface);
            BorderBrush = Theme.B(Theme.Border);
            BorderThickness = new Thickness(0, 0, 0, 1);
            Padding = new Thickness(18, 0, 18, 0);

            var g = UI.MakeGrid(cols: "auto,*,auto,*,auto");

            // ── left: logo + greeting ──
            var logoTxt = UI.Text("🎓", 18, false, "#ffffff", emoji: true);
            logoTxt.HorizontalAlignment = HorizontalAlignment.Center;
            var logo = new Border
            {
                Width = 36, Height = 36,
                CornerRadius = new CornerRadius(9),
                Background = Theme.B(Theme.Green600),
                Child = logoTxt,
                VerticalAlignment = VerticalAlignment.Center
            };

            int h = DateTime.Now.Hour;
            string part = h < 12 ? "Morning" : h < 18 ? "Afternoon" : "Evening";
            var titleCol = UI.VBox(1,
                UI.Text("StudyMate Pro", 14, true, Theme.TextMain),
                UI.Text($"Good {part}, {SettingsService.UserName}!", 10, false, Theme.TextSub, emoji: true));
            titleCol.Margin = new Thickness(10, 0, 0, 0);
            titleCol.VerticalAlignment = VerticalAlignment.Center;

            var left = UI.HBox(0, logo, titleCol);
            left.VerticalAlignment = VerticalAlignment.Center;
            g.Children.Add(UI.At(left, 0, 0));

            // ── center: date pill ──
            var datePill = new Border
            {
                Background = Theme.B(Theme.Surface2),
                BorderBrush = Theme.B(Theme.Border),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(16),
                Padding = new Thickness(14, 5, 14, 5),
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                Child = UI.Text("📅 " + DateTime.Now.ToString("dddd, d MMMM yyyy", CultureInfo.InvariantCulture),
                                12, false, Theme.TextSub, emoji: true)
            };
            g.Children.Add(UI.At(datePill, 0, 2));

            // ── right: score + buttons ──
            var stats = TaskService.GetStats();
            string scoreText = stats.Total == 0 ? "🪙 0" : $"🪙 {stats.Completed}/{stats.Total}";
            var score = UI.Badge(scoreText, "#fffbeb", "#92400e", "#fcd34d", 12, 16);
            score.Padding = new Thickness(12, 5, 12, 5);
            score.ToolTip = "Completed / total tasks";

            var darkBtn = UI.GhostBtn(Theme.Dark ? "☀️ Light" : "🌙 Dark",
                () => SettingsService.Theme = Theme.Dark ? "light" : "dark", 32, 12, 12);
            var notesBtn = UI.BlueBtn("📝 Notes", () => MainWindow.Instance.SwitchTab("notes"), 34, 12.5, 12);
            var newBtn = UI.PrimaryBtn("✚ New Task", () => MainWindow.Instance.OpenTaskDialog(), 36, 13, 14);

            var right = UI.HBox(10, score, darkBtn, notesBtn, newBtn);
            right.VerticalAlignment = VerticalAlignment.Center;
            g.Children.Add(UI.At(right, 0, 4));

            Child = g;
        }
    }

    // ─────────────────────────────────────────────────────────────
    //  AlertBanner — upcoming tasks (next 3 days) as chips
    // ─────────────────────────────────────────────────────────────
    public class AlertBanner : Border
    {
        public AlertBanner()
        {
            Height = 38;
            Reload();
        }

        public void Reload()
        {
            Background = Theme.B(Theme.Dark ? Theme.Green900 : Theme.Green50);
            BorderBrush = Theme.B(Theme.Dark ? Theme.Green800 : Theme.Green100);
            BorderThickness = new Thickness(0, 0, 0, 1);
            Padding = new Thickness(16, 0, 16, 0);

            var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

            string today = DateTime.Today.ToString("yyyy-MM-dd");
            string limit = DateTime.Today.AddDays(3).ToString("yyyy-MM-dd");
            var upcoming = Db.Data.Tasks
                .Where(t => !t.IsDone && !string.IsNullOrEmpty(t.DueDate)
                            && string.Compare(t.DueDate, today, StringComparison.Ordinal) >= 0
                            && string.Compare(t.DueDate, limit, StringComparison.Ordinal) <= 0)
                .OrderBy(t => t.DueDate).ToList();

            if (upcoming.Count == 0)
            {
                row.Children.Add(UI.Text("✨  Nothing due in the next 3 days — enjoy the calm!",
                                         12, true, Theme.Dark ? Theme.Green200 : Theme.Green600, emoji: true));
            }
            else
            {
                var prefix = UI.Text("📅 Next 3 Days:", 12, true,
                                     Theme.Dark ? Theme.Green100 : Theme.Green800, emoji: true);
                prefix.Margin = new Thickness(0, 0, 10, 0);
                row.Children.Add(prefix);

                string chipBg = Theme.Dark ? "#0f2d1f" : "#ffffff";
                string chipBd = Theme.Dark ? Theme.Green800 : Theme.Green100;
                string chipFg = Theme.Dark ? Theme.Green100 : "#374151";

                foreach (var t in upcoming.Take(4))
                {
                    string name = t.Title.Length > 26 ? t.Title.Substring(0, 25) + "…" : t.Title;
                    var chip = new Border
                    {
                        Background = Theme.B(chipBg),
                        BorderBrush = Theme.B(chipBd),
                        BorderThickness = new Thickness(1),
                        CornerRadius = new CornerRadius(12),
                        Padding = new Thickness(9, 2, 9, 2),
                        Margin = new Thickness(0, 0, 8, 0),
                        VerticalAlignment = VerticalAlignment.Center,
                        Child = UI.HBox(6,
                            UI.Dot(Theme.PriorityDot(t.Priority), 7),
                            UI.Text($"{name} · {AlertsDialog.FormatDate(t.DueDate)}", 11, false, chipFg, emoji: true))
                    };
                    row.Children.Add(chip);
                }
                if (upcoming.Count > 4)
                    row.Children.Add(UI.Text($"+{upcoming.Count - 4} more", 11, true,
                                             Theme.Dark ? Theme.Green200 : Theme.Green600));
            }

            Child = row;
        }
    }

    // ─────────────────────────────────────────────────────────────
    //  Sidebar — profile · overview · routines card · filters · nav
    // ─────────────────────────────────────────────────────────────
    public class Sidebar : Border
    {
        public Sidebar()
        {
            Width = 220;
            Reload();
        }

        public void Reload()
        {
            Background = Theme.B(Theme.Surface);
            BorderBrush = Theme.B(Theme.Border);
            BorderThickness = new Thickness(0, 0, 1, 0);

            var stats = TaskService.GetStats();

            // ── profile block ──
            var avatarTxt = UI.Text(SettingsService.UserAvatar, 22, false, Theme.TextMain, emoji: true);
            avatarTxt.HorizontalAlignment = HorizontalAlignment.Center;
            var avatar = new Border
            {
                Width = 46, Height = 46,
                CornerRadius = new CornerRadius(23),
                Background = Theme.B(Theme.Green50),
                BorderBrush = Theme.B(Theme.Green200),
                BorderThickness = new Thickness(2),
                Cursor = Cursors.Hand,
                Child = avatarTxt,
                ToolTip = "Edit profile"
            };
            avatar.MouseLeftButtonUp += (s, e) =>
            { e.Handled = true; new ProfileDialog { Owner = MainWindow.Instance }.ShowDialog(); };

            var nameCol = UI.VBox(2,
                UI.Text(SettingsService.UserName, 14, true, Theme.TextMain, emoji: true),
                UI.Text(SettingsService.UserUni, 10, false, Theme.TextSub, emoji: true));
            nameCol.Margin = new Thickness(10, 0, 0, 0);
            nameCol.VerticalAlignment = VerticalAlignment.Center;

            var profileChip = UI.Btn("✏️ Profile",
                () => new ProfileDialog { Owner = MainWindow.Instance }.ShowDialog(),
                "#fffbeb", "#fef3c7", "#92400e", 28, 11, true, 8, 10);
            var alertsChip = UI.Btn("🔔 Alerts",
                () => new AlertsDialog { Owner = MainWindow.Instance }.ShowDialog(),
                Theme.Green50, Theme.Green100, Theme.Green800, 28, 11, true, 8, 10);

            var profileBlock = UI.VBox(10,
                UI.HBox(0, avatar, nameCol),
                UI.VBox(4,
                    UI.Text($"Overall progress · {stats.CompletionPct}%", 10, false, Theme.TextSub),
                    UI.Progress(stats.CompletionPct, 5)),
                UI.HBox(8, profileChip, alertsChip));
            profileBlock.Margin = new Thickness(14, 14, 14, 12);

            // ── overview grid ──
            var overview = new UniformGrid { Columns = 2 };
            overview.Children.Add(OverviewCell(stats.Total.ToString(), "Total", Theme.Blue));
            overview.Children.Add(OverviewCell(stats.Pending.ToString(), "Pending", "#f59e0b"));
            overview.Children.Add(OverviewCell(stats.Completed.ToString(), "Done", Theme.Green600));
            overview.Children.Add(OverviewCell(stats.High.ToString(), "Urgent ⚡", Theme.Danger));

            // ── routines card ──
            var pr = RoutineService.GetAllProgress();
            var routineInner = UI.MakeGrid(cols: "auto,*,auto");
            var rIcon = UI.Text("📚", 22, false, Theme.TextMain, emoji: true);
            rIcon.Margin = new Thickness(0, 0, 8, 0);
            routineInner.Children.Add(UI.At(rIcon, 0, 0));
            routineInner.Children.Add(UI.At(UI.VBox(2,
                UI.Text("Daily Routines", 12, true, Theme.Dark ? "#fde68a" : "#92400e"),
                UI.Text($"{pr.Done}/{pr.Total} done today", 10, false, Theme.Dark ? "#fcd34d" : "#a16207")), 0, 1));
            var newBadge = UI.Badge("NEW", Theme.Green600, "#ffffff", null, 9, 8);
            newBadge.Padding = new Thickness(7, 1, 7, 1);
            routineInner.Children.Add(UI.At(newBadge, 0, 2));

            var routineCard = new Border
            {
                Background = Theme.B(Theme.Dark ? "#3b2f0b" : "#fffbeb"),
                BorderBrush = Theme.B(Theme.Dark ? "#a16207" : "#fde68a"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(12, 12, 12, 12),
                Cursor = Cursors.Hand,
                Child = routineInner,
                ToolTip = "Open daily routines"
            };
            routineCard.MouseLeftButtonUp += (s, e) =>
            { e.Handled = true; new RoutinesDialog { Owner = MainWindow.Instance }.ShowDialog(); };

            // ── add task ──
            var addBtn = UI.PrimaryBtn("✚ Add New Task", () => MainWindow.Instance.OpenTaskDialog(), 42, 13, 14);

            // ── filters ──
            var filters = UI.VBox(4,
                FilterBtn("📋 All Tasks", "all", stats.Total),
                FilterBtn("⏳ Pending", "pending", stats.Pending),
                FilterBtn("✅ Completed", "completed", stats.Completed),
                FilterBtn("🔴 High Priority", "high", stats.High));

            // ── nav links ──
            var nav = UI.VBox(3,
                NavBtn("🗓️ Daily Routines", "routines"),
                NavBtn("🏫 Class Routine", "classes"),
                NavBtn("📝 Notes", "notes"),
                NavBtn("📅 Calendar", "calendar"),
                NavBtn("⚙️ Settings", "settings"));

            var body = UI.VBox(0,
                UI.SectionLabel("Overview"),
                overview,
                UI.Spacer(12),
                routineCard,
                UI.Spacer(12),
                addBtn,
                UI.Spacer(16),
                UI.SectionLabel("Filter"),
                filters,
                UI.Spacer(16),
                UI.SectionLabel("Navigate"),
                nav,
                UI.Spacer(12));
            body.Margin = new Thickness(12, 8, 12, 8);

            var root = UI.MakeGrid(rows: "auto,auto,*");
            root.Children.Add(UI.At(profileBlock, 0, 0));
            root.Children.Add(UI.At(UI.HLine(), 1, 0));
            root.Children.Add(UI.At(UI.Scroll(body), 2, 0));

            Child = root;
        }

        private static Border OverviewCell(string value, string label, string color)
        {
            var v = UI.Text(value, 21, true, color);
            v.HorizontalAlignment = HorizontalAlignment.Center;
            var l = UI.Text(label, 10, false, Theme.TextSub, emoji: true);
            l.HorizontalAlignment = HorizontalAlignment.Center;

            return new Border
            {
                Background = Theme.B(Theme.Dark ? "#0f172a" : "#f8fafc"),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(8, 8, 8, 8),
                Margin = new Thickness(3),
                Child = UI.VBox(2, v, l)
            };
        }

        private Border FilterBtn(string text, string filter, int count)
        {
            bool active = MainWindow.Instance != null && MainWindow.Instance.CurrentFilter == filter
                          && MainWindow.Instance.CurrentTab == "tasks";

            var label = UI.Text(text, 12.5, active, active ? "#ffffff" : (Theme.Dark ? "#cbd5e1" : "#374151"), emoji: true);
            var countLbl = UI.Text(count.ToString(), 11, true,
                                   active ? "#ffffff" : Theme.TextSub);
            countLbl.HorizontalAlignment = HorizontalAlignment.Right;

            var g = UI.MakeGrid(cols: "*,auto");
            g.Children.Add(UI.At(label, 0, 0));
            g.Children.Add(UI.At(countLbl, 0, 1));

            var b = new Border
            {
                Height = 34,
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12, 0, 12, 0),
                Cursor = Cursors.Hand,
                Background = active ? Theme.B(Theme.Green600) : Brushes.Transparent,
                Child = g
            };
            g.VerticalAlignment = VerticalAlignment.Center;
            b.MouseEnter += (s, e) => { if (!active) b.Background = Theme.B(Theme.Dark ? "#334155" : "#f0fdf4"); };
            b.MouseLeave += (s, e) => { if (!active) b.Background = Brushes.Transparent; };
            b.MouseLeftButtonUp += (s, e) => { e.Handled = true; MainWindow.Instance.SetFilter(filter); };
            return b;
        }

        private Border NavBtn(string text, string tab)
        {
            bool active = MainWindow.Instance != null && MainWindow.Instance.CurrentTab == tab;
            var label = UI.Text(text, 12.5, active, active ? Theme.Green600 : (Theme.Dark ? "#cbd5e1" : "#374151"), emoji: true);
            label.VerticalAlignment = VerticalAlignment.Center;
            var b = new Border
            {
                Height = 32,
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12, 0, 12, 0),
                Cursor = Cursors.Hand,
                Background = active ? Theme.B(Theme.Green50) : Brushes.Transparent,
                Child = label
            };
            b.MouseEnter += (s, e) => { if (!active) b.Background = Theme.B(Theme.HoverFill); };
            b.MouseLeave += (s, e) => { if (!active) b.Background = Brushes.Transparent; };
            b.MouseLeftButtonUp += (s, e) => { e.Handled = true; MainWindow.Instance.SwitchTab(tab); };
            return b;
        }
    }

    // ─────────────────────────────────────────────────────────────
    //  WeekPanel — 7-day view + routines mini-view
    // ─────────────────────────────────────────────────────────────
    public class WeekPanel : Border
    {
        public WeekPanel()
        {
            Width = 200;
            Reload();
        }

        public void Reload()
        {
            Background = Theme.B(Theme.Surface);
            BorderBrush = Theme.B(Theme.Border);
            BorderThickness = new Thickness(1, 0, 0, 0);

            var days = new StackPanel();
            for (int i = 0; i < 7; i++)
            {
                var date = DateTime.Today.AddDays(i);
                string key = date.ToString("yyyy-MM-dd");
                var tasks = TaskService.GetByDate(key);
                bool isToday = i == 0;
                string dayLabel = isToday ? "Today" : date.ToString("ddd d MMM", CultureInfo.InvariantCulture);

                var head = UI.MakeGrid(cols: "*,auto");
                head.Children.Add(UI.At(UI.Text(dayLabel, 12, true,
                    isToday ? "#ffffff" : Theme.TextMain), 0, 0));

                if (tasks.Count > 0)
                {
                    var cnt = UI.Text(tasks.Count.ToString(), 10.5, true,
                                      isToday ? Theme.Green600 : "#ffffff");
                    cnt.HorizontalAlignment = HorizontalAlignment.Center;
                    head.Children.Add(UI.At(new Border
                    {
                        Width = 20, Height = 20,
                        CornerRadius = new CornerRadius(10),
                        Background = Theme.B(isToday ? "#ffffff" : Theme.Green600),
                        Child = cnt
                    }, 0, 1));
                }
                else
                {
                    head.Children.Add(UI.At(UI.Text("— Free", 10.5, false,
                        isToday ? Theme.Green100 : Theme.TextMuted), 0, 1));
                }

                var inner = new StackPanel();
                inner.Children.Add(head);
                if (isToday)
                {
                    foreach (var t in tasks.Take(3))
                    {
                        var r = UI.HBox(6, UI.Dot(Theme.PriorityDot(t.Priority), 6),
                                        UI.Text(t.Title, 10.5, false, "#ffffff", emoji: true));
                        r.Margin = new Thickness(0, 5, 0, 0);
                        inner.Children.Add(r);
                    }
                    if (tasks.Count > 3)
                    {
                        var more = UI.Text($"+{tasks.Count - 3} more…", 10, false, Theme.Green100);
                        more.Margin = new Thickness(0, 4, 0, 0);
                        inner.Children.Add(more);
                    }
                }

                days.Children.Add(new Border
                {
                    Background = Theme.B(isToday ? Theme.Green600 : (Theme.Dark ? "#0f172a" : "#f8fafc")),
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(10, 7, 10, 7),
                    Margin = new Thickness(0, 0, 0, 6),
                    Child = inner
                });
            }

            // routines mini-view
            string period = RoutineService.CurrentPeriod();
            var routines = RoutineService.GetPeriod(period);
            var progress = RoutineService.GetProgress(period);

            var mini = new StackPanel();
            mini.Children.Add(UI.Text($"{RoutineService.PeriodIcon(period)} {RoutineService.PeriodTitle(period)} Session",
                                      12, true, Theme.TextMain, emoji: true));
            mini.Children.Add(UI.Spacer(3));
            mini.Children.Add(UI.Text(
                progress.Total > 0 && progress.Done == progress.Total
                    ? "✅ All done today!"
                    : $"{progress.Done} / {progress.Total} done today",
                10, false, Theme.TextSub, emoji: true));
            mini.Children.Add(UI.Spacer(8));

            foreach (var r in routines.Take(4))
            {
                var row = UI.MakeGrid(cols: "auto,*");
                var check = RoutinesDialog.MakeCheck(r.DoneToday, () => RoutineService.Toggle(r.Id), 20);
                check.Margin = new Thickness(0, 0, 8, 0);
                row.Children.Add(UI.At(check, 0, 0));
                var txt = UI.Text(r.Text, 11, false, r.DoneToday ? Theme.TextMuted : Theme.TextMain, emoji: true);
                if (r.DoneToday) txt.TextDecorations = TextDecorations.Strikethrough;
                row.Children.Add(UI.At(txt, 0, 1));
                row.Margin = new Thickness(0, 0, 0, 7);
                mini.Children.Add(row);
            }

            var openBtn = UI.Btn("Open Routines →",
                () => new RoutinesDialog { Owner = MainWindow.Instance }.ShowDialog(),
                Theme.Dark ? "#3b2f0b" : "#fffbeb",
                Theme.Dark ? "#4d3d0e" : "#fef3c7",
                Theme.Dark ? "#fcd34d" : "#92400e", 28, 11, true, 6, 8);

            var content = UI.VBox(0,
                UI.SectionLabel("Week View"),
                days,
                UI.Spacer(8),
                UI.HLine(),
                UI.Spacer(10),
                UI.SectionLabel("Daily Routines"),
                mini,
                UI.Spacer(4),
                openBtn);
            content.Margin = new Thickness(12, 12, 12, 12);

            Child = UI.Scroll(content);
        }
    }
}
