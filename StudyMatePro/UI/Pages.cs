using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using StudyMatePro.Core;

namespace StudyMatePro.UI
{
    public class AppPage : ContentControl
    {
        public virtual void Reload() { }

        protected static Grid Toolbar(UIElement left, UIElement right)
        {
            var g = UI.MakeGrid(cols: "*,auto");
            g.Children.Add(UI.At(left, 0, 0));
            if (right != null) g.Children.Add(UI.At(right, 0, 1));
            g.Margin = new Thickness(20, 14, 20, 10);
            return g;
        }

        protected static StackPanel EmptyState(string icon, string title, string subtitle, Border actionBtn = null)
        {
            var p = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 60, 0, 0) };
            var i = UI.Text(icon, 52, false, Theme.TextMain, emoji: true);
            i.HorizontalAlignment = HorizontalAlignment.Center;
            var t = UI.Text(title, 16, true, Theme.TextMain);
            t.HorizontalAlignment = HorizontalAlignment.Center;
            t.Margin = new Thickness(0, 12, 0, 4);
            var s = UI.Text(subtitle, 12, false, Theme.TextSub);
            s.HorizontalAlignment = HorizontalAlignment.Center;
            p.Children.Add(i); p.Children.Add(t); p.Children.Add(s);
            if (actionBtn != null)
            {
                actionBtn.HorizontalAlignment = HorizontalAlignment.Center;
                actionBtn.Margin = new Thickness(0, 16, 0, 0);
                p.Children.Add(actionBtn);
            }
            return p;
        }
    }

    // ─────────────────────────────────────────────────────────────
    //  TaskCard — shared by Tasks page and Calendar page
    // ─────────────────────────────────────────────────────────────
    public static class TaskCards
    {
        public static Border Build(TaskItem t, Window owner)
        {
            var cat = TaskService.CategoryOf(t.CategoryId);

            // title row
            var titleRow = new StackPanel { Orientation = Orientation.Horizontal };
            var title = UI.Text(t.Title, 15, true,
                t.IsDone ? Theme.TextMuted : Theme.TextMain, emoji: true);
            if (t.IsDone) title.TextDecorations = TextDecorations.Strikethrough;
            title.Margin = new Thickness(0, 0, 10, 0);
            title.MaxWidth = 420;
            titleRow.Children.Add(title);
            titleRow.Children.Add(UI.PriorityBadge(t.Priority));
            if (t.IsDone)
            {
                var done = UI.Badge("✓ Done", Theme.Green50, Theme.Green600, Theme.Green200);
                done.Margin = new Thickness(8, 0, 0, 0);
                titleRow.Children.Add(done);
            }

            // meta row
            var meta = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 5, 0, 0) };
            string dateStr = AlertsDialog.FormatDate(t.DueDate);
            string timeStr = string.IsNullOrEmpty(t.DueTime) ? "" : " · " + ClassService.To12h(t.DueTime);
            var dateLbl = UI.Text($"📅 {dateStr}{timeStr}", 11, false,
                t.IsOverdue ? Theme.Danger : Theme.TextSub, emoji: true);
            if (t.IsOverdue) dateLbl.FontWeight = FontWeights.Bold;
            dateLbl.Margin = new Thickness(0, 0, 12, 0);
            meta.Children.Add(dateLbl);
            var catDot = UI.Dot(cat.Color, 7);
            catDot.Margin = new Thickness(0, 0, 5, 0);
            meta.Children.Add(catDot);
            meta.Children.Add(UI.Text($"{cat.Icon} {cat.Name}", 11, false, Theme.TextSub, emoji: true));
            if (t.IsOverdue)
            {
                var od = UI.Badge("Overdue", "#fef2f2", "#b91c1c", "#fca5a5");
                od.Margin = new Thickness(12, 0, 0, 0);
                meta.Children.Add(od);
            }

            var content = new StackPanel();
            content.Children.Add(titleRow);
            content.Children.Add(meta);
            if (!string.IsNullOrWhiteSpace(t.Description))
            {
                var desc = UI.Text(t.Description, 11, false, Theme.TextMuted, emoji: true);
                desc.Margin = new Thickness(0, 4, 0, 0);
                desc.MaxWidth = 520;
                content.Children.Add(desc);
            }

            // action buttons
            var complete = MakeCompleteBtn(t);
            complete.Margin = new Thickness(0, 0, 6, 0);
            var edit = UI.IconBtn("✏️", () => new TaskDialog(t) { Owner = owner }.ShowDialog(), 28, "Edit task");
            edit.Margin = new Thickness(0, 0, 4, 0);
            var del = UI.IconBtn("🗑️", () =>
            {
                if (ConfirmDialog.AskDelete(owner, $"\"{t.Title}\""))
                {
                    TaskService.Delete(t.Id);
                    Toast.Show("Task deleted", "info");
                }
            }, 28, "Delete task");

            var actions = UI.HBox(0, complete, edit, del);
            actions.VerticalAlignment = VerticalAlignment.Center;

            var g = UI.MakeGrid(cols: "*,auto");
            g.Children.Add(UI.At(content, 0, 0));
            g.Children.Add(UI.At(actions, 0, 1));

            var card = UI.Card(g);
            card.Margin = new Thickness(0, 0, 0, 6);
            card.MouseEnter += (s, e) => card.BorderBrush = Theme.B(Theme.Green200);
            card.MouseLeave += (s, e) => card.BorderBrush = Theme.B(Theme.Border);
            return card;
        }

        private static Border MakeCompleteBtn(TaskItem t)
        {
            bool done = t.IsDone;
            var mark = UI.Text("✓", 15, true, done ? "#ffffff" : Theme.Green600);
            mark.HorizontalAlignment = HorizontalAlignment.Center;
            if (!done) mark.Visibility = Visibility.Hidden;

            var b = new Border
            {
                Width = 32, Height = 32,
                CornerRadius = new CornerRadius(16),
                Cursor = Cursors.Hand,
                Background = done ? Theme.B(Theme.Green600) : Brushes.Transparent,
                BorderBrush = Theme.B(Theme.Green600),
                BorderThickness = new Thickness(2),
                VerticalAlignment = VerticalAlignment.Center,
                Child = mark,
                ToolTip = done ? "Mark as pending" : "Mark as completed"
            };
            b.MouseEnter += (s, e) =>
            { if (!done) { b.Background = Theme.B(Theme.Green600); mark.Foreground = Theme.B("#ffffff"); mark.Visibility = Visibility.Visible; } };
            b.MouseLeave += (s, e) =>
            { if (!done) { b.Background = Brushes.Transparent; mark.Visibility = Visibility.Hidden; } };
            b.MouseLeftButtonUp += (s, e) =>
            {
                e.Handled = true;
                if (done)
                {
                    TaskService.Uncomplete(t.Id);
                    Toast.Show("Task moved back to pending", "info");
                }
                else
                {
                    int id = t.Id;
                    TaskService.Complete(id);
                    Toast.ShowUndo($"\"{Trunc(t.Title, 24)}\" completed!", () => TaskService.Uncomplete(id));
                }
            };
            return b;
        }

        public static string Trunc(string s, int n) => s.Length <= n ? s : s.Substring(0, n - 1) + "…";
    }

    // ─────────────────────────────────────────────────────────────
    //  TasksPage
    // ─────────────────────────────────────────────────────────────
    public class TasksPage : AppPage
    {
        public override void Reload()
        {
            string filter = MainWindow.Instance.CurrentFilter;
            string status = filter switch { "pending" => "pending", "completed" => "completed", _ => "" };
            string priority = filter == "high" ? "high" : "";
            var tasks = TaskService.GetAll(status, priority);
            if (filter == "high") tasks = tasks.Where(t => !t.IsDone).ToList();

            string heading = filter switch
            {
                "pending" => "⏳ Pending Tasks",
                "completed" => "✅ Completed Tasks",
                "high" => "🔴 High Priority",
                _ => "📋 All Tasks"
            };

            var left = UI.VBox(2,
                UI.Text(heading, 18, true, Theme.TextMain, emoji: true),
                UI.Text($"{tasks.Count} task{(tasks.Count == 1 ? "" : "s")} · sorted by priority, then due date",
                        11.5, false, Theme.TextSub));
            var addBtn = UI.PrimaryBtn("✚ Add Task", () => MainWindow.Instance.OpenTaskDialog(), 36, 13, 14);
            addBtn.VerticalAlignment = VerticalAlignment.Center;

            var root = new StackPanel();
            root.Children.Add(Toolbar(left, addBtn));

            // "nothing pending today" banner
            string today = DateTime.Today.ToString("yyyy-MM-dd");
            bool nonePendingToday = !Db.Data.Tasks.Any(t => !t.IsDone && t.DueDate == today);
            if (nonePendingToday && filter != "completed")
            {
                var banner = new Border
                {
                    Background = Theme.B(Theme.Dark ? "#0f2d1f" : Theme.Green50),
                    BorderBrush = Theme.B(Theme.Dark ? Theme.Green800 : Theme.Green100),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(10),
                    Padding = new Thickness(14, 10, 14, 10),
                    Margin = new Thickness(20, 0, 20, 10),
                    Child = UI.Text("✓  No pending tasks for today — great job!", 12.5, true,
                                    Theme.Dark ? Theme.Green200 : Theme.Green600, emoji: true)
                };
                root.Children.Add(banner);
            }

            var list = new StackPanel { Margin = new Thickness(20, 0, 20, 14) };
            if (tasks.Count == 0)
            {
                list.Children.Add(EmptyState("✨", "No tasks here", "Every big journey starts with one small task.",
                    UI.PrimaryBtn("✚ Add Your First Task", () => MainWindow.Instance.OpenTaskDialog(), 38, 13, 18)));
            }
            else
            {
                foreach (var t in tasks)
                    list.Children.Add(TaskCards.Build(t, MainWindow.Instance));
            }
            root.Children.Add(list);

            Content = UI.Scroll(root);
        }
    }

    // ─────────────────────────────────────────────────────────────
    //  NotesPage
    // ─────────────────────────────────────────────────────────────
    public class NotesPage : AppPage
    {
        private string _search = "";
        private int _categoryFilter;

        public override void Reload()
        {
            var notes = NoteService.GetAll(_search, _categoryFilter);

            var left = UI.VBox(2,
                UI.Text("📝 Notes", 18, true, Theme.TextMain, emoji: true),
                UI.Text($"{notes.Count} note{(notes.Count == 1 ? "" : "s")}", 11.5, false, Theme.TextSub));

            var searchBox = UI.Input(34, 12.5);
            searchBox.Width = 200;
            searchBox.Text = _search;
            searchBox.ToolTip = "Search title & content (বাংলা supported)";
            searchBox.TextChanged += (s, e) => { _search = searchBox.Text; RebuildList(); };

            var newBtn = UI.BlueBtn("✚ New Note",
                () => new NoteDialog { Owner = MainWindow.Instance }.ShowDialog(), 34, 12.5, 14);

            var right = UI.HBox(8, searchBox, newBtn);
            right.VerticalAlignment = VerticalAlignment.Center;

            // category chips
            var chips = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(20, 0, 20, 10) };
            chips.Children.Add(CategoryChip("All", 0));
            foreach (var c in Db.Data.Categories)
                chips.Children.Add(CategoryChip($"{c.Icon} {c.Name}", c.Id));

            _listHost = new StackPanel { Margin = new Thickness(20, 0, 20, 14) };
            RebuildListInto(_listHost, notes);

            var root = new StackPanel();
            root.Children.Add(Toolbar(left, right));
            root.Children.Add(chips);
            root.Children.Add(_listHost);
            Content = UI.Scroll(root);

            // restore focus/caret to search if user was typing
            if (!string.IsNullOrEmpty(_search))
            {
                searchBox.Focus();
                searchBox.CaretIndex = searchBox.Text.Length;
            }
        }

        private StackPanel _listHost;

        private void RebuildList()
        {
            if (_listHost == null) return;
            RebuildListInto(_listHost, NoteService.GetAll(_search, _categoryFilter));
        }

        private void RebuildListInto(StackPanel host, List<Note> notes)
        {
            host.Children.Clear();
            if (notes.Count == 0)
            {
                host.Children.Add(EmptyState("📝", "No notes found",
                    string.IsNullOrEmpty(_search) ? "Capture ideas, class notes, anything." : "Try a different search.",
                    UI.BlueBtn("✚ New Note", () => new NoteDialog { Owner = MainWindow.Instance }.ShowDialog(), 36, 13, 16)));
                return;
            }
            foreach (var n in notes)
                host.Children.Add(NoteRow(n));
        }

        private Border CategoryChip(string label, int id)
        {
            bool active = _categoryFilter == id;
            var b = UI.Btn(label,
                () => { _categoryFilter = id; Reload(); },
                active ? Theme.Green600 : Theme.Surface2,
                active ? Theme.Green700 : (Theme.Dark ? "#475569" : "#e5e7eb"),
                active ? "#ffffff" : Theme.TextSub,
                28, 11.5, active, 14, 12);
            b.Margin = new Thickness(0, 0, 8, 0);
            return b;
        }

        private Border NoteRow(Note n)
        {
            string barColor = n.Color == "#ffffff" ? "#e5e7eb" : n.Color;
            var cat = TaskService.CategoryOf(n.CategoryId);

            var bar = new Border
            {
                Width = 5,
                Background = Theme.B(barColor),
                CornerRadius = new CornerRadius(3, 0, 0, 3)
            };

            string preview = (n.Content ?? "").Replace("\r", " ").Replace("\n", " ");
            if (preview.Length > 80) preview = preview.Substring(0, 79) + "…";

            var titleRow = UI.HBox(8,
                UI.Text(n.Title, 15, true, Theme.TextMain, emoji: true),
                UI.Text($"{cat.Icon} {cat.Name}", 11, false, Theme.TextSub, emoji: true));

            var info = UI.VBox(3,
                titleRow,
                string.IsNullOrWhiteSpace(preview) ? null : UI.Text(preview, 12, false, Theme.TextSub, emoji: true),
                UI.Text($"📅 {n.UpdatedAt}", 10.5, false, Theme.TextMuted, emoji: true));
            info.VerticalAlignment = VerticalAlignment.Center;

            var viewB = UI.IconBtn("👁️", () => new NoteViewerDialog(n) { Owner = MainWindow.Instance }.ShowDialog(), 30, "View note");
            var editB = UI.IconBtn("✏️", () => new NoteDialog(n) { Owner = MainWindow.Instance }.ShowDialog(), 30, "Edit note");
            var delB = UI.IconBtn("🗑️", () =>
            {
                if (ConfirmDialog.AskDelete(MainWindow.Instance, $"\"{n.Title}\""))
                {
                    NoteService.Delete(n.Id);
                    Toast.Show("Note deleted", "info");
                }
            }, 30, "Delete note");
            var actions = UI.HBox(4, viewB, editB, delB);
            actions.VerticalAlignment = VerticalAlignment.Center;

            var inner = UI.MakeGrid(cols: "auto,*,auto");
            inner.Children.Add(UI.At(bar, 0, 0));
            var infoWrap = new Border { Child = info, Padding = new Thickness(12, 9, 8, 9) };
            inner.Children.Add(UI.At(infoWrap, 0, 1));
            var actWrap = new Border { Child = actions, Padding = new Thickness(0, 0, 10, 0) };
            inner.Children.Add(UI.At(actWrap, 0, 2));

            var card = new Border
            {
                Background = Theme.B(Theme.Surface),
                BorderBrush = Theme.B(Theme.Border),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Margin = new Thickness(0, 0, 0, 6),
                Cursor = Cursors.Hand,
                Child = inner
            };
            card.MouseEnter += (s, e) => card.BorderBrush = Theme.B(Theme.Green200);
            card.MouseLeave += (s, e) => card.BorderBrush = Theme.B(Theme.Border);
            card.MouseLeftButtonUp += (s, e) =>
            { e.Handled = true; new NoteViewerDialog(n) { Owner = MainWindow.Instance }.ShowDialog(); };
            return card;
        }
    }

    // ─────────────────────────────────────────────────────────────
    //  ClassesPage — timetable / list toggle
    // ─────────────────────────────────────────────────────────────
    public class ClassesPage : AppPage
    {
        private bool _timetable = true;

        public override void Reload()
        {
            var classes = ClassService.GetAll();

            var left = UI.VBox(2,
                UI.Text("🏫 Class Routine", 18, true, Theme.TextMain, emoji: true),
                UI.Text($"{classes.Count} class{(classes.Count == 1 ? "" : "es")} in your weekly schedule",
                        11.5, false, Theme.TextSub));

            var ttBtn = UI.Btn("📅 Timetable", () => { _timetable = true; Reload(); },
                _timetable ? Theme.Blue : Theme.Surface2, _timetable ? Theme.BlueHover : Theme.HoverFill,
                _timetable ? "#ffffff" : Theme.TextSub, 32, 12, _timetable, 8, 12);
            ttBtn.Margin = new Thickness(0, 0, 6, 0);
            var listBtn = UI.Btn("📋 List", () => { _timetable = false; Reload(); },
                !_timetable ? Theme.Blue : Theme.Surface2, !_timetable ? Theme.BlueHover : Theme.HoverFill,
                !_timetable ? "#ffffff" : Theme.TextSub, 32, 12, !_timetable, 8, 12);
            listBtn.Margin = new Thickness(0, 0, 12, 0);
            var addBtn = UI.BlueBtn("✚ Add Class",
                () => new ClassDialog { Owner = MainWindow.Instance }.ShowDialog(), 36, 13, 14);

            var right = UI.HBox(0, ttBtn, listBtn, addBtn);
            right.VerticalAlignment = VerticalAlignment.Center;

            var root = new StackPanel();
            root.Children.Add(Toolbar(left, right));

            if (classes.Count == 0)
            {
                root.Children.Add(EmptyState("🏫", "No classes yet", "Add your weekly classes to build your timetable.",
                    UI.BlueBtn("✚ Add Class", () => new ClassDialog { Owner = MainWindow.Instance }.ShowDialog(), 38, 13, 18)));
            }
            else if (_timetable)
            {
                root.Children.Add(BuildTimetable(classes));
                root.Children.Add(BuildLegend(classes));
            }
            else
            {
                root.Children.Add(BuildList(classes));
            }

            Content = UI.Scroll(root);
        }

        private static int HourOf(string hhmm)
        {
            if (TimeSpan.TryParseExact(hhmm ?? "", "hh\\:mm", CultureInfo.InvariantCulture, out var t))
                return t.Hours;
            return 9;
        }

        private static double MinutesOf(string hhmm)
        {
            if (TimeSpan.TryParseExact(hhmm ?? "", "hh\\:mm", CultureInfo.InvariantCulture, out var t))
                return t.TotalMinutes;
            return 540;
        }

        private FrameworkElement BuildTimetable(List<ClassRoutine> classes)
        {
            var activeDays = ClassService.DayOrder.Where(d => classes.Any(c => c.Days.Contains(d))).ToList();
            if (activeDays.Count == 0) activeDays = new List<string> { "Sun", "Mon", "Tue", "Wed", "Thu" };

            const int firstHour = 8, lastHour = 20;   // 8 AM → 8 PM
            int slotCount = lastHour - firstHour;

            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(56) });
            foreach (var _ in activeDays)
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(32) });
            for (int i = 0; i < slotCount; i++)
                g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(64) });

            string todayName = DateTime.Now.DayOfWeek switch
            {
                DayOfWeek.Sunday => "Sun", DayOfWeek.Monday => "Mon", DayOfWeek.Tuesday => "Tue",
                DayOfWeek.Wednesday => "Wed", DayOfWeek.Thursday => "Thu",
                DayOfWeek.Friday => "Fri", _ => "Sat"
            };

            // header row
            for (int d = 0; d < activeDays.Count; d++)
            {
                bool isToday = activeDays[d] == todayName;
                var lbl = UI.Text(activeDays[d] + (isToday ? " · Today" : ""), 12, true,
                                  isToday ? Theme.Green600 : Theme.TextMain);
                lbl.HorizontalAlignment = HorizontalAlignment.Center;
                var head = new Border
                {
                    Background = Theme.B(Theme.Dark ? "#0f172a" : "#f8fafc"),
                    BorderBrush = Theme.B(isToday ? Theme.Green600 : Theme.Border),
                    BorderThickness = new Thickness(0, 0, 0, isToday ? 2 : 1),
                    Child = lbl
                };
                g.Children.Add(UI.At(head, 0, d + 1));
            }

            // time labels + gridlines
            for (int r = 0; r < slotCount; r++)
            {
                int hour24 = firstHour + r;
                int h12 = hour24 % 12; if (h12 == 0) h12 = 12;
                string ampm = hour24 < 12 ? "AM" : "PM";
                var lbl = UI.Text($"{h12} {ampm}", 10.5, false, Theme.TextSub);
                lbl.HorizontalAlignment = HorizontalAlignment.Right;
                lbl.VerticalAlignment = VerticalAlignment.Top;
                lbl.Margin = new Thickness(0, 2, 8, 0);
                g.Children.Add(UI.At(lbl, r + 1, 0));

                for (int d = 0; d < activeDays.Count; d++)
                {
                    var cellBg = new Border
                    {
                        Background = r % 2 == 1
                            ? Theme.B(Theme.Dark ? "#16233b" : "#f9fafe")
                            : Brushes.Transparent,
                        BorderBrush = Theme.B(Theme.Border),
                        BorderThickness = new Thickness(0, 0, d == activeDays.Count - 1 ? 0 : 1, 1)
                    };
                    g.Children.Add(UI.At(cellBg, r + 1, d + 1));
                }
            }

            // class blocks
            for (int ci = 0; ci < classes.Count; ci++)
            {
                var c = classes[ci];
                var (bg, fg) = ClassService.CourseColor(ci);
                int startRow = Math.Max(0, Math.Min(slotCount - 1, HourOf(c.StartTime) - firstHour));
                double durationH = Math.Max(0.5, (MinutesOf(c.EndTime) - MinutesOf(c.StartTime)) / 60.0);
                int span = Math.Max(1, Math.Min(slotCount - startRow, (int)Math.Ceiling(durationH)));

                foreach (var day in c.Days)
                {
                    int d = activeDays.IndexOf(day);
                    if (d < 0) continue;

                    var inner = UI.VBox(1,
                        UI.Text(c.Name, 11, true, fg, emoji: true),
                        string.IsNullOrEmpty(c.Room) && string.IsNullOrEmpty(c.Teacher)
                            ? null
                            : UI.Text($"{c.Room}{(c.Room != "" && c.Teacher != "" ? " · " : "")}{c.Teacher}", 9, false, fg),
                        UI.Text($"{ClassService.To12h(c.StartTime)}–{ClassService.To12h(c.EndTime)}", 9, false, fg));

                    var cls = c;
                    var block = new Border
                    {
                        Background = Theme.B(bg),
                        CornerRadius = new CornerRadius(6),
                        Margin = new Thickness(3),
                        Padding = new Thickness(6, 4, 6, 4),
                        Cursor = Cursors.Hand,
                        ToolTip = "Click to edit",
                        Child = inner
                    };
                    block.MouseLeftButtonUp += (s, e) =>
                    { e.Handled = true; new ClassDialog(cls) { Owner = MainWindow.Instance }.ShowDialog(); };
                    g.Children.Add(UI.At(block, startRow + 1, d + 1, span));
                }
            }

            var card = UI.Card(g, padding: new Thickness(0));
            card.Margin = new Thickness(20, 0, 20, 8);
            card.ClipToBounds = true;
            return card;
        }

        private FrameworkElement BuildLegend(List<ClassRoutine> classes)
        {
            var wrap = new WrapPanel { Margin = new Thickness(20, 0, 20, 14) };
            for (int i = 0; i < classes.Count; i++)
            {
                var (bg, fg) = ClassService.CourseColor(i);
                var chip = UI.Badge($"● {classes[i].Name}", bg, fg, null, 10.5);
                chip.Margin = new Thickness(0, 0, 8, 6);
                wrap.Children.Add(chip);
            }
            return wrap;
        }

        private FrameworkElement BuildList(List<ClassRoutine> classes)
        {
            string todayName = DateTime.Now.DayOfWeek switch
            {
                DayOfWeek.Sunday => "Sun", DayOfWeek.Monday => "Mon", DayOfWeek.Tuesday => "Tue",
                DayOfWeek.Wednesday => "Wed", DayOfWeek.Thursday => "Thu",
                DayOfWeek.Friday => "Fri", _ => "Sat"
            };

            var root = new StackPanel { Margin = new Thickness(20, 0, 20, 14) };
            foreach (var day in ClassService.DayOrder)
            {
                var todaysClasses = classes.Where(c => c.Days.Contains(day))
                                           .OrderBy(c => c.StartTime).ToList();
                if (todaysClasses.Count == 0) continue;

                bool isToday = day == todayName;
                string fullDay = day switch
                {
                    "Sun" => "Sunday", "Mon" => "Monday", "Tue" => "Tuesday", "Wed" => "Wednesday",
                    "Thu" => "Thursday", "Fri" => "Friday", _ => "Saturday"
                };
                var head = UI.Text($"📍 {fullDay}{(isToday ? " (Today)" : "")}", 11.5, true,
                                   isToday ? Theme.Green600 : Theme.TextSub, emoji: true);
                head.Margin = new Thickness(2, 8, 0, 6);
                root.Children.Add(head);

                foreach (var c in todaysClasses)
                {
                    int idx = classes.IndexOf(c);
                    var (bg, fg) = ClassService.CourseColor(idx);

                    var timeChip = UI.Badge($"{ClassService.To12h(c.StartTime)} – {ClassService.To12h(c.EndTime)}",
                        Theme.Surface, Theme.BlueDeep, "#bfdbfe", 11);
                    timeChip.VerticalAlignment = VerticalAlignment.Center;

                    string sub = string.Join(" · ", new[] { c.Room, c.Teacher }.Where(x => !string.IsNullOrEmpty(x)));
                    var info = UI.VBox(2,
                        UI.Text(c.Name, 13, true, Theme.Dark ? "#93c5fd" : Theme.BlueDeep, emoji: true),
                        sub == "" ? null : UI.Text(sub, 11, false, Theme.Dark ? "#60a5fa" : Theme.Blue, emoji: true));
                    info.Margin = new Thickness(12, 0, 0, 0);
                    info.VerticalAlignment = VerticalAlignment.Center;

                    var remChip = UI.Badge($"🔔 {c.ReminderMin} min", Theme.Green50, Theme.Green800, Theme.Green200);
                    remChip.VerticalAlignment = VerticalAlignment.Center;
                    remChip.Margin = new Thickness(0, 0, 8, 0);

                    var cls = c;
                    var editB = UI.IconBtn("✏️", () => new ClassDialog(cls) { Owner = MainWindow.Instance }.ShowDialog(), 28, "Edit class");
                    editB.Margin = new Thickness(0, 0, 4, 0);
                    var delB = UI.IconBtn("🗑️", () =>
                    {
                        if (ConfirmDialog.AskDelete(MainWindow.Instance, $"\"{cls.Name}\""))
                        {
                            ClassService.Delete(cls.Id);
                            Toast.Show("Class deleted", "info");
                        }
                    }, 28, "Delete class");
                    var actions = UI.HBox(0, remChip, editB, delB);
                    actions.VerticalAlignment = VerticalAlignment.Center;

                    var row = UI.MakeGrid(cols: "auto,*,auto");
                    row.Children.Add(UI.At(timeChip, 0, 0));
                    row.Children.Add(UI.At(info, 0, 1));
                    row.Children.Add(UI.At(actions, 0, 2));

                    var card = new Border
                    {
                        Background = Theme.B(Theme.Dark ? "#1e3a5f" : "#eff6ff"),
                        BorderBrush = Theme.B(Theme.Dark ? "#1e40af" : "#bfdbfe"),
                        BorderThickness = new Thickness(1),
                        CornerRadius = new CornerRadius(10),
                        Padding = new Thickness(12, 10, 12, 10),
                        Margin = new Thickness(0, 0, 0, 6),
                        Child = row
                    };
                    card.MouseEnter += (s, e) => card.BorderBrush = Theme.B(Theme.Blue);
                    card.MouseLeave += (s, e) => card.BorderBrush = Theme.B(Theme.Dark ? "#1e40af" : "#bfdbfe");
                    root.Children.Add(card);
                }
            }
            return root;
        }
    }

    // ─────────────────────────────────────────────────────────────
    //  CalendarPage
    // ─────────────────────────────────────────────────────────────
    public class CalendarPage : AppPage
    {
        private DateTime _selected = DateTime.Today;

        public override void Reload()
        {
            var g = UI.MakeGrid(cols: "310,*");

            // left panel
            var cal = new System.Windows.Controls.Calendar
            {
                SelectedDate = _selected,
                DisplayDate = _selected,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 8, 0, 8)
            };
            cal.SelectedDatesChanged += (s, e) =>
            {
                if (cal.SelectedDate.HasValue)
                {
                    _selected = cal.SelectedDate.Value;
                    Reload();
                }
            };
            // release mouse capture so a single click selects (well-known WPF Calendar quirk)
            cal.PreviewMouseUp += (s, e) =>
            {
                if (Mouse.Captured != null && Mouse.Captured != cal) Mouse.Capture(null);
            };

            var addBtn = UI.PrimaryBtn("✚ Add Task for This Day",
                () => MainWindow.Instance.OpenTaskDialog(_selected.ToString("yyyy-MM-dd")), 38, 13, 14);

            var leftCol = UI.VBox(10,
                UI.Text("📅 Calendar", 16, true, Theme.TextMain, emoji: true),
                cal,
                addBtn);
            leftCol.Margin = new Thickness(18, 16, 18, 16);

            var leftPanel = new Border
            {
                Background = Theme.B(Theme.Surface),
                BorderBrush = Theme.B(Theme.Border),
                BorderThickness = new Thickness(0, 0, 1, 0),
                Child = leftCol
            };
            g.Children.Add(UI.At(leftPanel, 0, 0));

            // right panel
            var tasks = TaskService.GetByDate(_selected.ToString("yyyy-MM-dd"));
            var right = new StackPanel { Margin = new Thickness(20, 16, 20, 16) };
            right.Children.Add(UI.Text(
                $"Tasks for {_selected.ToString("dddd, d MMMM yyyy", CultureInfo.InvariantCulture)} ({tasks.Count})",
                14, true, Theme.TextMain));
            right.Children.Add(UI.Spacer(10));
            if (tasks.Count == 0)
            {
                right.Children.Add(EmptyState("📭", "No tasks for this day", "Click a date or add a new task."));
            }
            else
            {
                foreach (var t in tasks)
                    right.Children.Add(TaskCards.Build(t, MainWindow.Instance));
            }
            g.Children.Add(UI.At(UI.Scroll(right), 0, 1));

            Content = g;
        }
    }

    // ─────────────────────────────────────────────────────────────
    //  RoutinesPage
    // ─────────────────────────────────────────────────────────────
    public class RoutinesPage : AppPage
    {
        public override void Reload()
        {
            var overall = RoutineService.GetAllProgress();
            string nowPeriod = RoutineService.CurrentPeriod();

            var left = UI.VBox(2,
                UI.Text("🗓️ Daily Routines", 18, true, Theme.TextMain, emoji: true),
                UI.Text($"Today: {overall.Done}/{overall.Total} done · {RoutineService.PeriodIcon(nowPeriod)} {RoutineService.PeriodTitle(nowPeriod)} session",
                        11.5, false, Theme.TextSub, emoji: true));
            var addBtn = UI.PrimaryBtn("✚ Add Routine",
                () => new RoutinesDialog(nowPeriod) { Owner = MainWindow.Instance }.ShowDialog(), 34, 12.5, 14);
            addBtn.VerticalAlignment = VerticalAlignment.Center;

            var root = new StackPanel();
            root.Children.Add(Toolbar(left, addBtn));

            // overall progress card
            bool allDone = overall.Total > 0 && overall.Done == overall.Total;
            var pctTxt = UI.Text($"{overall.Pct}%", 15, true, Theme.Green600);
            pctTxt.HorizontalAlignment = HorizontalAlignment.Center;
            var circle = new Border
            {
                Width = 64, Height = 64,
                CornerRadius = new CornerRadius(32),
                BorderBrush = Theme.B(Theme.Green600),
                BorderThickness = new Thickness(3),
                Background = Theme.B(Theme.Dark ? "#0f2d1f" : "#ffffff"),
                Child = pctTxt,
                VerticalAlignment = VerticalAlignment.Center
            };
            pctTxt.VerticalAlignment = VerticalAlignment.Center;

            var progCol = UI.VBox(6,
                UI.Text("Today's Overall Progress", 14, true, Theme.TextMain),
                UI.Text(allDone ? "✅ All done today! Great work!" : $"{overall.Done} of {overall.Total} routines completed",
                        11.5, false, allDone ? Theme.Green600 : Theme.TextSub, emoji: true),
                UI.Progress(overall.Pct, 7));
            progCol.VerticalAlignment = VerticalAlignment.Center;

            var progGrid = UI.MakeGrid(cols: "*,16,auto");
            progGrid.Children.Add(UI.At(progCol, 0, 0));
            progGrid.Children.Add(UI.At(circle, 0, 2));

            var progCard = new Border
            {
                Background = Theme.B(Theme.Dark ? "#0f2d1f" : "#f0fdf4"),
                BorderBrush = Theme.B(Theme.Dark ? Theme.Green800 : Theme.Green100),
                BorderThickness = new Thickness(1.5),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(20, 16, 20, 16),
                Margin = new Thickness(20, 0, 20, 14),
                Child = progGrid
            };
            root.Children.Add(progCard);

            foreach (var period in new[] { "morning", "day", "night" })
                root.Children.Add(PeriodSection(period, period == nowPeriod));

            Content = UI.Scroll(root);
        }

        private FrameworkElement PeriodSection(string period, bool isNow)
        {
            var items = RoutineService.GetPeriod(period);
            var pr = RoutineService.GetProgress(period);

            (string bg, string bd, string fg) = period switch
            {
                "morning" => (Theme.Dark ? "#3b2f0b" : "#fffbeb", Theme.Dark ? "#a16207" : "#fde68a", Theme.Dark ? "#fcd34d" : "#92400e"),
                "day"     => (Theme.Dark ? "#172554" : "#eff6ff", Theme.Dark ? "#1e40af" : "#bfdbfe", Theme.Dark ? "#93c5fd" : "#1e40af"),
                _         => (Theme.Dark ? "#2e1065" : "#f3e8ff", Theme.Dark ? "#6d28d9" : "#d8b4fe", Theme.Dark ? "#c4b5fd" : "#7e22ce"),
            };

            // header
            var headRow = new StackPanel { Orientation = Orientation.Horizontal };
            headRow.Children.Add(UI.Text(RoutineService.PeriodIcon(period), 20, false, fg, emoji: true));
            var titleCol = UI.VBox(1,
                UI.Text($"{RoutineService.PeriodTitle(period)} Routines", 14, true, fg),
                UI.Text($"{pr.Done}/{pr.Total} done", 10.5, false, fg));
            titleCol.Margin = new Thickness(10, 0, 10, 0);
            headRow.Children.Add(titleCol);
            if (isNow)
            {
                var now = UI.Badge("NOW", fg, Theme.Dark ? "#0f172a" : "#ffffff", null, 10, 8);
                now.VerticalAlignment = VerticalAlignment.Center;
                headRow.Children.Add(now);
            }

            var plusBtn = UI.Btn("＋", () => new RoutinesDialog(period) { Owner = MainWindow.Instance }.ShowDialog(),
                "#00000000", "#00000000", fg, 28, 15, true, 6, 8, tooltip: "Add routine");

            var headGrid = UI.MakeGrid(cols: "*,110,auto");
            headGrid.Children.Add(UI.At(headRow, 0, 0));
            var miniBar = UI.Progress(pr.Pct, 6, fg);
            miniBar.VerticalAlignment = VerticalAlignment.Center;
            headGrid.Children.Add(UI.At(miniBar, 0, 1));
            plusBtn.Margin = new Thickness(10, 0, 0, 0);
            headGrid.Children.Add(UI.At(plusBtn, 0, 2));

            var header = new Border
            {
                Background = Theme.B(bg),
                BorderBrush = Theme.B(bd),
                BorderThickness = new Thickness(1, 1, 1, 0),
                CornerRadius = new CornerRadius(10, 10, 0, 0),
                Padding = new Thickness(14, 10, 14, 10),
                Child = headGrid
            };

            // items
            var list = new StackPanel();
            if (items.Count == 0)
            {
                var empty = UI.Text("🌿 No routines in this period yet.", 12, false, Theme.TextSub, emoji: true);
                empty.Margin = new Thickness(4, 6, 4, 6);
                list.Children.Add(empty);
            }
            foreach (var r in items)
            {
                var row = UI.MakeGrid(cols: "auto,*,auto");
                var check = RoutinesDialog.MakeCheck(r.DoneToday, () => RoutineService.Toggle(r.Id));
                check.Margin = new Thickness(0, 0, 10, 0);
                row.Children.Add(UI.At(check, 0, 0));

                var txt = UI.Text(r.Text, 13, false, r.DoneToday ? Theme.TextMuted : Theme.TextMain, emoji: true);
                if (r.DoneToday) txt.TextDecorations = TextDecorations.Strikethrough;
                txt.VerticalAlignment = VerticalAlignment.Center;
                row.Children.Add(UI.At(txt, 0, 1));

                UIElement tail;
                if (r.DoneToday)
                {
                    tail = UI.Badge("✓ Done", Theme.Green50, Theme.Green600, Theme.Green200);
                }
                else
                {
                    var rr = r;
                    tail = UI.IconBtn("✕", () =>
                    {
                        if (ConfirmDialog.AskDelete(MainWindow.Instance, "this routine"))
                            RoutineService.Delete(rr.Id);
                    }, 24, "Delete routine", 11);
                }
                if (tail is FrameworkElement tfe) tfe.VerticalAlignment = VerticalAlignment.Center;
                row.Children.Add(UI.At(tail, 0, 2));
                row.Margin = new Thickness(0, 0, 0, 8);
                list.Children.Add(row);
            }

            var body = new Border
            {
                Background = Theme.B(Theme.Surface),
                BorderBrush = Theme.B(bd),
                BorderThickness = new Thickness(1, 0, 1, 1),
                CornerRadius = new CornerRadius(0, 0, 10, 10),
                Padding = new Thickness(14, 12, 14, 6),
                Child = list
            };

            var section = UI.VBox(0, header, body);
            section.Margin = new Thickness(20, 0, 20, 14);
            return section;
        }
    }

    // ─────────────────────────────────────────────────────────────
    //  SettingsPage
    // ─────────────────────────────────────────────────────────────
    public class SettingsPage : AppPage
    {
        public override void Reload()
        {
            var root = new StackPanel { Margin = new Thickness(28, 20, 28, 24), MaxWidth = 720, HorizontalAlignment = HorizontalAlignment.Left };

            // ── Appearance ──
            var themeRow = UI.HBox(8,
                ChoiceBtn("☀️ Light", !Theme.Dark, () => SettingsService.Theme = "light"),
                ChoiceBtn("🌙 Dark", Theme.Dark, () => SettingsService.Theme = "dark"));
            var fontRow = UI.HBox(8,
                ChoiceBtn("Small", SettingsService.FontSize == 12, () => SettingsService.FontSize = 12),
                ChoiceBtn("Medium", SettingsService.FontSize == 13, () => SettingsService.FontSize = 13),
                ChoiceBtn("Large", SettingsService.FontSize == 15, () => SettingsService.FontSize = 15));
            root.Children.Add(Group("🎨 Appearance", UI.VBox(12,
                UI.Field("Theme", themeRow),
                UI.Field("Font Size", fontRow))));

            // ── Profile ──
            var nameBox = UI.Input(38); nameBox.Text = SettingsService.UserName; nameBox.Width = 200;
            var uniBox = UI.Input(38); uniBox.Text = SettingsService.UserUni; uniBox.Width = 240;
            var saveBtn = UI.PrimaryBtn("💾 Save", () =>
            {
                SettingsService.SaveProfile(nameBox.Text, uniBox.Text, SettingsService.UserAvatar);
                Toast.Show("Profile saved!", "success");
            }, 38, 13, 16);
            root.Children.Add(Group("👤 Profile", UI.HBox(10,
                UI.Field("Name", nameBox), UI.Field("University", uniBox),
                AlignBottom(saveBtn))));

            // ── Notifications ──
            var notif = new CheckBox
            {
                Content = "Enable task & class reminders",
                IsChecked = SettingsService.NotificationsEnabled,
                FontSize = 13,
                Foreground = Theme.B(Theme.TextMain),
                VerticalContentAlignment = VerticalAlignment.Center
            };
            notif.Checked += (s, e) => SettingsService.NotificationsEnabled = true;
            notif.Unchecked += (s, e) => SettingsService.NotificationsEnabled = false;
            root.Children.Add(Group("🔔 Notifications", notif));

            // ── Categories ──
            var catList = new WrapPanel();
            foreach (var c in Db.Data.Categories)
            {
                var chip = UI.Badge($"{c.Icon} {c.Name}", Theme.Surface2, Theme.TextMain, Theme.Border, 11.5);
                chip.Margin = new Thickness(0, 0, 8, 8);
                catList.Children.Add(chip);
            }
            var catBox = UI.Input(38); catBox.Width = 220;
            var catAdd = UI.PrimaryBtn("➕ Add", () =>
            {
                if (string.IsNullOrWhiteSpace(catBox.Text))
                {
                    ConfirmDialog.Error(MainWindow.Instance, "Category name cannot be empty.");
                    return;
                }
                if (Db.Data.Categories.Any(x => x.Name.Equals(catBox.Text.Trim(), StringComparison.OrdinalIgnoreCase)))
                {
                    ConfirmDialog.Error(MainWindow.Instance, "That category already exists.");
                    return;
                }
                SettingsService.AddCategory(catBox.Text);
                Toast.Show("Category added!", "success");
                Reload();
            }, 38, 13, 16);
            root.Children.Add(Group("🏷️ Categories", UI.VBox(10,
                catList,
                UI.HBox(10, UI.Field("New category name", catBox), AlignBottom(catAdd)))));

            // ── Data management ──
            var exportJson = UI.BlueBtn("📤 Export JSON", ExportJson, 36, 12.5, 14);
            var exportCsv = UI.BlueBtn("📊 Export CSV", ExportCsv, 36, 12.5, 14);
            var importJson = UI.BlueBtn("📥 Import JSON", ImportJson, 36, 12.5, 14);
            var backup = UI.GhostBtn("🗄️ Backup", () =>
            {
                string p = Db.Backup();
                if (p != "") Toast.Show("Backup created!", "success", 4000);
                else Toast.Show("Backup failed — see studymate.log", "error");
            }, 36, 12.5, 14);
            var clear = UI.DangerBtn("🗑️ Clear Completed Tasks", () =>
            {
                int done = Db.Data.Tasks.Count(t => t.IsDone);
                if (done == 0) { Toast.Show("No completed tasks to clear", "info"); return; }
                if (ConfirmDialog.Ask(MainWindow.Instance, "Clear completed?",
                        $"Delete all {done} completed task(s)? This cannot be undone.", "Clear"))
                {
                    int n = TaskService.ClearCompleted();
                    Toast.Show($"Cleared {n} completed task(s)", "success");
                }
            }, 36, 12.5, 14);

            var dataRow1 = UI.HBox(8, exportJson, exportCsv, importJson, backup);
            root.Children.Add(Group("💾 Data Management", UI.VBox(10, dataRow1, clear)));

            // ── About ──
            root.Children.Add(Group("ℹ️ About", UI.VBox(4,
                UI.Text("StudyMate Pro v2.0 — C# Edition", 13, true, Theme.TextMain),
                UI.Text("Stack: C# 12 · .NET 8 · WPF · JSON storage (no external packages)", 11.5, false, Theme.TextSub),
                UI.Text("Shortcuts:  Ctrl+N New Task · Ctrl+Shift+N New Note · Ctrl+D Theme · Ctrl+1…5 Tabs · Esc Close dialog",
                        11.5, false, Theme.TextSub))));

            Content = UI.Scroll(root);
        }

        private static FrameworkElement AlignBottom(Border btn)
        {
            btn.VerticalAlignment = VerticalAlignment.Bottom;
            return btn;
        }

        private static Border Group(string title, UIElement content)
        {
            var card = UI.Card(UI.VBox(12,
                UI.Text(title, 15, true, Theme.TextMain, emoji: true),
                content), padding: new Thickness(18, 14, 18, 16));
            card.Margin = new Thickness(0, 0, 0, 14);
            return card;
        }

        private static Border ChoiceBtn(string text, bool active, Action onClick)
        {
            return UI.Btn(text, onClick,
                active ? Theme.Green600 : Theme.Surface2,
                active ? Theme.Green700 : Theme.HoverFill,
                active ? "#ffffff" : Theme.TextSub,
                34, 12.5, active, 8, 16);
        }

        private void ExportJson()
        {
            var dlg = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "JSON files (*.json)|*.json",
                FileName = $"studymate_export_{DateTime.Now:yyyyMMdd}.json"
            };
            if (dlg.ShowDialog() == true)
            {
                try
                {
                    File.WriteAllText(dlg.FileName, Db.ExportJson());
                    Toast.Show("Exported JSON!", "success");
                }
                catch (Exception ex)
                {
                    Db.LogError("ExportJson", ex);
                    Toast.Show("Export failed — see studymate.log", "error");
                }
            }
        }

        private void ExportCsv()
        {
            var dlg = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "CSV files (*.csv)|*.csv",
                FileName = $"studymate_tasks_{DateTime.Now:yyyyMMdd}.csv"
            };
            if (dlg.ShowDialog() == true)
            {
                try
                {
                    File.WriteAllText(dlg.FileName, TaskService.ExportCsv(), System.Text.Encoding.UTF8);
                    Toast.Show("Exported CSV!", "success");
                }
                catch (Exception ex)
                {
                    Db.LogError("ExportCsv", ex);
                    Toast.Show("Export failed — see studymate.log", "error");
                }
            }
        }

        private void ImportJson()
        {
            var dlg = new Microsoft.Win32.OpenFileDialog { Filter = "JSON files (*.json)|*.json" };
            if (dlg.ShowDialog() == true)
            {
                if (!ConfirmDialog.Ask(MainWindow.Instance, "Import data?",
                        "Importing will REPLACE all current data. A backup will be created first. Continue?", "Import"))
                    return;
                Db.Backup();
                try
                {
                    string json = File.ReadAllText(dlg.FileName);
                    if (Db.ImportJson(json))
                    {
                        Toast.Show("Data imported!", "success");
                        Theme.Dark = SettingsService.Theme == "dark";
                        MainWindow.Instance.RefreshEverything();
                    }
                    else
                    {
                        Toast.Show("Invalid JSON file", "error");
                    }
                }
                catch (Exception ex)
                {
                    Db.LogError("ImportJson", ex);
                    Toast.Show("Import failed — see studymate.log", "error");
                }
            }
        }
    }
}
