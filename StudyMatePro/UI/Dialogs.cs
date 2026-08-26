using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using StudyMatePro.Core;

namespace StudyMatePro.UI
{
    // ─────────────────────────────────────────────────────────────
    //  Shared small helpers used by several dialogs
    // ─────────────────────────────────────────────────────────────
    internal static class DlgHelpers
    {
        public static readonly string[] AllDays = { "Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat" };

        /// <summary>Row of day-toggle pills. Returns the panel + live selected set.</summary>
        public static (StackPanel panel, HashSet<string> selected) DayToggles(IEnumerable<string> preselected)
        {
            var selected = new HashSet<string>(preselected ?? Array.Empty<string>());
            var panel = new StackPanel { Orientation = Orientation.Horizontal };

            foreach (var day in AllDays)
            {
                var label = UI.Text(day, 12, true, selected.Contains(day) ? "#ffffff" : (Theme.Dark ? "#cbd5e1" : "#374151"));
                label.HorizontalAlignment = HorizontalAlignment.Center;
                var pill = new Border
                {
                    Width = 50,
                    Height = 34,
                    CornerRadius = new CornerRadius(8),
                    Margin = new Thickness(0, 0, 6, 0),
                    Cursor = Cursors.Hand,
                    Background = Theme.B(selected.Contains(day) ? Theme.Green600 : Theme.Surface2),
                    Child = label
                };
                string d = day;
                pill.MouseLeftButtonUp += (s, e) =>
                {
                    e.Handled = true;
                    if (selected.Contains(d))
                    {
                        selected.Remove(d);
                        pill.Background = Theme.B(Theme.Surface2);
                        label.Foreground = Theme.B(Theme.Dark ? "#cbd5e1" : "#374151");
                    }
                    else
                    {
                        selected.Add(d);
                        pill.Background = Theme.B(Theme.Green600);
                        label.Foreground = Theme.B("#ffffff");
                    }
                };
                panel.Children.Add(pill);
            }
            return (panel, selected);
        }

        /// <summary>AM/PM time picker (HH combo, MM combo, AM/PM combo). Returns the panel + a reader → "HH:mm" 24h.</summary>
        public static (StackPanel panel, Func<string> read) TimePicker(string hhmm24)
        {
            int h24 = 9, min = 0;
            if (TimeSpan.TryParseExact(hhmm24 ?? "", "hh\\:mm", CultureInfo.InvariantCulture, out var t))
            { h24 = t.Hours; min = t.Minutes; }

            int h12 = h24 % 12; if (h12 == 0) h12 = 12;
            bool pm = h24 >= 12;

            var hours = new ComboBox { Width = 66, Height = 40, FontSize = 13, VerticalContentAlignment = VerticalAlignment.Center };
            for (int i = 1; i <= 12; i++) hours.Items.Add(i.ToString());
            hours.SelectedIndex = h12 - 1;

            var mins = new ComboBox { Width = 66, Height = 40, FontSize = 13, VerticalContentAlignment = VerticalAlignment.Center };
            for (int i = 0; i < 60; i += 5) mins.Items.Add(i.ToString("00"));
            mins.SelectedIndex = Math.Min(min / 5, 11);

            var ampm = new ComboBox { Width = 60, Height = 40, FontSize = 13, VerticalContentAlignment = VerticalAlignment.Center };
            ampm.Items.Add("AM"); ampm.Items.Add("PM");
            ampm.SelectedIndex = pm ? 1 : 0;

            var colon = UI.Text(":", 15, true, Theme.TextSub);
            colon.Margin = new Thickness(4, 0, 4, 0);
            var panel = new StackPanel { Orientation = Orientation.Horizontal };
            panel.Children.Add(hours);
            panel.Children.Add(colon);
            panel.Children.Add(mins);
            var gap = UI.Spacer(0); gap.Width = 6; panel.Children.Add(gap);
            panel.Children.Add(ampm);

            string Read()
            {
                int hh = hours.SelectedIndex + 1;      // 1..12
                int mm = mins.SelectedIndex * 5;
                bool isPm = ampm.SelectedIndex == 1;
                int h = hh % 12 + (isPm ? 12 : 0);
                return $"{h:00}:{mm:00}";
            }
            return (panel, Read);
        }

        /// <summary>Category ComboBox bound to Db categories. Returns combo + reader → category id.</summary>
        public static (ComboBox combo, Func<int> read) CategoryCombo(int selectedId)
        {
            var cats = Db.Data.Categories.ToList();
            var cb = UI.Combo(38);
            int idx = 0;
            for (int i = 0; i < cats.Count; i++)
            {
                cb.Items.Add($"{cats[i].Icon} {cats[i].Name}");
                if (cats[i].Id == selectedId) idx = i;
            }
            if (cb.Items.Count > 0) cb.SelectedIndex = Math.Min(idx, cb.Items.Count - 1);
            int ReadId() => cats.Count == 0 ? 1 : cats[Math.Max(0, cb.SelectedIndex)].Id;
            return (cb, ReadId);
        }
    }

    // ─────────────────────────────────────────────────────────────
    //  TaskDialog — add / edit a task
    // ─────────────────────────────────────────────────────────────
    public class TaskDialog : ModalWindow
    {
        public TaskDialog(TaskItem existing = null, string presetDate = null)
            : base(existing == null ? "✚" : "✏️",
                   existing == null ? "Add New Task" : "Edit Task",
                   "Stay on top of your studies", 470)
        {
            var titleBox = UI.Input(40);
            titleBox.Text = existing?.Title ?? "";

            var descBox = UI.Input(74, 13, multiline: true);
            descBox.Text = existing?.Description ?? "";

            var prCombo = UI.Combo(38, "🔴 High", "🟡 Medium", "🟢 Low");
            prCombo.SelectedIndex = (existing?.Priority ?? "medium") switch
            { "high" => 0, "medium" => 1, _ => 2 };

            var datePick = new DatePicker { Height = 40, FontSize = 13, VerticalContentAlignment = VerticalAlignment.Center };
            string initDate = existing?.DueDate ?? presetDate ?? DateTime.Today.ToString("yyyy-MM-dd");
            if (DateTime.TryParseExact(initDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dd))
                datePick.SelectedDate = dd;
            else datePick.SelectedDate = DateTime.Today;

            var (timePanel, readTime) = DlgHelpers.TimePicker(existing?.DueTime ?? "09:00");
            var (catCombo, readCat) = DlgHelpers.CategoryCombo(existing?.CategoryId ?? 1);
            var (daysPanel, daysSel) = DlgHelpers.DayToggles(existing?.RecurDays);

            var grid = UI.MakeGrid(cols: "*,14,*");
            grid.Children.Add(UI.At(UI.Field("Priority", prCombo), 0, 0));
            grid.Children.Add(UI.At(UI.Field("Category", catCombo), 0, 2));

            var grid2 = UI.MakeGrid(cols: "*,14,*");
            grid2.Children.Add(UI.At(UI.Field("Due Date", datePick), 0, 0));
            grid2.Children.Add(UI.At(UI.Field("Due Time", timePanel), 0, 2));

            var cancel = UI.GhostBtn("Cancel", () => Close(), 38, 13, 18);
            cancel.Margin = new Thickness(0, 0, 8, 0);
            var save = UI.PrimaryBtn(existing == null ? "➕ Add Task" : "💾 Save Changes", () =>
            {
                if (string.IsNullOrWhiteSpace(titleBox.Text))
                {
                    ConfirmDialog.Error(this, "Task title cannot be empty.");
                    return;
                }
                string pr = prCombo.SelectedIndex switch { 0 => "high", 1 => "medium", _ => "low" };
                string date = (datePick.SelectedDate ?? DateTime.Today).ToString("yyyy-MM-dd");
                if (existing == null)
                {
                    TaskService.Add(titleBox.Text, descBox.Text, pr, date, readTime(),
                                    readCat(), daysSel.Count > 0, daysSel.ToList());
                    Toast.Show("Task added!", "success");
                }
                else
                {
                    existing.Title = titleBox.Text.Trim();
                    existing.Description = descBox.Text.Trim();
                    existing.Priority = pr;
                    existing.DueDate = date;
                    existing.DueTime = readTime();
                    existing.CategoryId = readCat();
                    existing.IsRecurring = daysSel.Count > 0;
                    existing.RecurDays = daysSel.ToList();
                    TaskService.Update(existing);
                    Toast.Show("Task updated!", "success");
                }
                Close();
            }, 38, 13, 20);

            var footer = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            footer.Children.Add(cancel);
            footer.Children.Add(save);

            Body.Children.Add(UI.Field("Task Title *", titleBox));
            Body.Children.Add(UI.Spacer(12));
            Body.Children.Add(UI.Field("Description", descBox));
            Body.Children.Add(UI.Spacer(12));
            Body.Children.Add(grid);
            Body.Children.Add(UI.Spacer(12));
            Body.Children.Add(grid2);
            Body.Children.Add(UI.Spacer(12));
            Body.Children.Add(UI.Field("Repeat On (optional)", daysPanel));
            Body.Children.Add(UI.Spacer(18));
            Body.Children.Add(footer);
        }
    }

    // ─────────────────────────────────────────────────────────────
    //  NoteDialog — add / edit note with color labels + auto-save
    // ─────────────────────────────────────────────────────────────
    public class NoteDialog : ModalWindow
    {
        private static readonly string[] NoteColors =
            { "#ffffff", "#fef9c3", "#dcfce7", "#dbeafe", "#fce7f3", "#f3e8ff", "#ffe4e6" };

        private string _color;
        private readonly Note _existing;
        private readonly DispatcherTimer _autoTimer;
        private readonly TextBlock _savedBadge;
        private readonly TextBox _titleBox;
        private readonly TextBox _contentBox;
        private readonly Func<int> _readCat;

        public NoteDialog(Note existing = null)
            : base(existing == null ? "📝" : "✏️",
                   existing == null ? "New Note" : "Edit Note",
                   existing == null ? "Capture your thoughts (বাংলা supported)" : "Auto-saves while you type", 500)
        {
            _existing = existing;
            _color = existing?.Color ?? "#ffffff";

            _titleBox = UI.Input(40);
            _titleBox.Text = existing?.Title ?? "";

            _contentBox = UI.Input(180, 13, multiline: true);
            _contentBox.Text = existing?.Content ?? "";

            var (catCombo, readCat) = DlgHelpers.CategoryCombo(existing?.CategoryId ?? 1);
            _readCat = readCat;

            // color swatches
            var swatchRow = new StackPanel { Orientation = Orientation.Horizontal };
            var swatches = new List<Border>();
            foreach (var col in NoteColors)
            {
                bool sel = col == _color;
                var sw = new Border
                {
                    Width = 30, Height = 30,
                    CornerRadius = new CornerRadius(15),
                    Margin = new Thickness(0, 0, 8, 0),
                    Cursor = Cursors.Hand,
                    Background = Theme.B(col == "#ffffff" && Theme.Dark ? "#e2e8f0" : col),
                    BorderBrush = Theme.B(sel ? Theme.Green600 : Theme.Border),
                    BorderThickness = new Thickness(sel ? 2.5 : 1)
                };
                string c = col;
                sw.MouseLeftButtonUp += (s, e) =>
                {
                    e.Handled = true;
                    _color = c;
                    foreach (var other in swatches)
                        { other.BorderBrush = Theme.B(Theme.Border); other.BorderThickness = new Thickness(1); }
                    sw.BorderBrush = Theme.B(Theme.Green600);
                    sw.BorderThickness = new Thickness(2.5);
                    ScheduleAutoSave();
                };
                swatches.Add(sw);
                swatchRow.Children.Add(sw);
            }

            _savedBadge = UI.Text("💾 Auto-saved", 11, true, Theme.Green600, emoji: true);
            _savedBadge.Visibility = Visibility.Hidden;

            _autoTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1500) };
            _autoTimer.Tick += (s, e) => { _autoTimer.Stop(); DoAutoSave(); };
            if (existing != null)
            {
                _titleBox.TextChanged += (s, e) => ScheduleAutoSave();
                _contentBox.TextChanged += (s, e) => ScheduleAutoSave();
            }

            var grid = UI.MakeGrid(cols: "*,14,*");
            grid.Children.Add(UI.At(UI.Field("Color Label", swatchRow), 0, 0));
            grid.Children.Add(UI.At(UI.Field("Category", catCombo), 0, 2));

            var cancel = UI.GhostBtn(existing == null ? "Cancel" : "Close", () => Close(), 38, 13, 18);
            cancel.Margin = new Thickness(0, 0, 8, 0);
            var save = UI.PrimaryBtn(existing == null ? "➕ Add Note" : "💾 Save Note", SaveAndClose, 38, 13, 20);

            var footer = UI.MakeGrid(cols: "auto,*,auto,auto");
            footer.Children.Add(UI.At(_savedBadge, 0, 0));
            footer.Children.Add(UI.At(cancel, 0, 2));
            footer.Children.Add(UI.At(save, 0, 3));

            Body.Children.Add(UI.Field("Note Title *", _titleBox));
            Body.Children.Add(UI.Spacer(12));
            Body.Children.Add(UI.Field("Content", _contentBox));
            Body.Children.Add(UI.Spacer(12));
            Body.Children.Add(grid);
            Body.Children.Add(UI.Spacer(18));
            Body.Children.Add(footer);
        }

        private void ScheduleAutoSave()
        {
            if (_existing == null) return;
            _autoTimer.Stop();
            _autoTimer.Start();
        }

        private void DoAutoSave()
        {
            if (_existing == null || string.IsNullOrWhiteSpace(_titleBox.Text)) return;
            ApplyToExisting();
            NoteService.Update(_existing);
            _savedBadge.Visibility = Visibility.Visible;
            var hide = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(2000) };
            hide.Tick += (s, e) => { hide.Stop(); _savedBadge.Visibility = Visibility.Hidden; };
            hide.Start();
        }

        private void ApplyToExisting()
        {
            _existing.Title = _titleBox.Text.Trim();
            _existing.Content = _contentBox.Text;
            _existing.Color = _color;
            _existing.CategoryId = _readCat();
        }

        private void SaveAndClose()
        {
            if (string.IsNullOrWhiteSpace(_titleBox.Text))
            {
                ConfirmDialog.Error(this, "Note title cannot be empty.");
                return;
            }
            _autoTimer.Stop();
            if (_existing == null)
            {
                NoteService.Add(_titleBox.Text, _contentBox.Text, _readCat(), _color);
                Toast.Show("Note added!", "success");
            }
            else
            {
                ApplyToExisting();
                NoteService.Update(_existing);
                Toast.Show("Note saved!", "success");
            }
            Close();
        }
    }

    // ─────────────────────────────────────────────────────────────
    //  NoteViewerDialog — full note reader
    // ─────────────────────────────────────────────────────────────
    public class NoteViewerDialog : ModalWindow
    {
        public NoteViewerDialog(Note note)
            : base("📖", note.Title, $"{note.UpdatedAt} · {TaskService.CategoryName(note.CategoryId)}", 540)
        {
            string body = string.IsNullOrWhiteSpace(note.Content) ? "(No content)" : note.Content;
            var contentText = UI.Text(body, 14, false, "#1f2937", wrap: true, emoji: true);
            contentText.LineHeight = 23;

            string bg = note.Color == "#ffffff" ? "#fafafa" : note.Color;
            var contentCard = new Border
            {
                Background = Theme.B(bg),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(16, 14, 16, 14),
                MaxHeight = 320,
                Child = UI.Scroll(contentText)
            };

            var edit = UI.GhostBtn("✏️ Edit Note", () =>
            {
                Close();
                new NoteDialog(note) { Owner = Owner }.ShowDialog();
            }, 38, 13, 16);
            edit.Margin = new Thickness(0, 0, 8, 0);

            var del = UI.DangerBtn("🗑️ Delete", () =>
            {
                if (ConfirmDialog.AskDelete(this, "this note"))
                {
                    NoteService.Delete(note.Id);
                    Toast.Show("Note deleted", "info");
                    Close();
                }
            }, 38, 13, 16);

            var footer = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            footer.Children.Add(edit);
            footer.Children.Add(del);

            Body.Children.Add(contentCard);
            Body.Children.Add(UI.Spacer(18));
            Body.Children.Add(footer);
        }
    }

    // ─────────────────────────────────────────────────────────────
    //  ClassDialog — add / edit a class
    // ─────────────────────────────────────────────────────────────
    public class ClassDialog : ModalWindow
    {
        private static readonly int[] ReminderChoices = { 5, 10, 15, 30, 60 };

        public ClassDialog(ClassRoutine existing = null)
            : base(existing == null ? "🏫" : "✏️",
                   existing == null ? "Add Class" : "Edit Class",
                   "Build your weekly timetable", 500)
        {
            var nameBox = UI.Input(40); nameBox.Text = existing?.Name ?? "";
            var roomBox = UI.Input(40); roomBox.Text = existing?.Room ?? "";
            var teacherBox = UI.Input(40); teacherBox.Text = existing?.Teacher ?? "";

            var remCombo = UI.Combo(38, "5 min before", "10 min before", "15 min before", "30 min before", "60 min before");
            int remIdx = Array.IndexOf(ReminderChoices, existing?.ReminderMin ?? 15);
            remCombo.SelectedIndex = remIdx < 0 ? 2 : remIdx;

            var (startPanel, readStart) = DlgHelpers.TimePicker(existing?.StartTime ?? "09:00");
            var (endPanel, readEnd) = DlgHelpers.TimePicker(existing?.EndTime ?? "10:00");
            var (daysPanel, daysSel) = DlgHelpers.DayToggles(existing?.Days);

            var g1 = UI.MakeGrid(cols: "*,14,*");
            g1.Children.Add(UI.At(UI.Field("Course Name *", nameBox), 0, 0));
            g1.Children.Add(UI.At(UI.Field("Room / Location", roomBox), 0, 2));

            var g2 = UI.MakeGrid(cols: "*,14,*");
            g2.Children.Add(UI.At(UI.Field("Teacher", teacherBox), 0, 0));
            g2.Children.Add(UI.At(UI.Field("Reminder Before", remCombo), 0, 2));

            var g3 = UI.MakeGrid(cols: "*,14,*");
            g3.Children.Add(UI.At(UI.Field("Start Time", startPanel), 0, 0));
            g3.Children.Add(UI.At(UI.Field("End Time", endPanel), 0, 2));

            var cancel = UI.GhostBtn("Cancel", () => Close(), 38, 13, 18);
            cancel.Margin = new Thickness(0, 0, 8, 0);
            var save = UI.BlueBtn(existing == null ? "➕ Add Class" : "💾 Save Changes", () =>
            {
                if (string.IsNullOrWhiteSpace(nameBox.Text))
                {
                    ConfirmDialog.Error(this, "Course name cannot be empty.");
                    return;
                }
                if (daysSel.Count == 0)
                {
                    ConfirmDialog.Error(this, "Select at least one day for this class.");
                    return;
                }
                int rem = ReminderChoices[Math.Max(0, remCombo.SelectedIndex)];
                var orderedDays = DlgHelpers.AllDays.Where(daysSel.Contains).ToList();
                if (existing == null)
                {
                    ClassService.Add(nameBox.Text, roomBox.Text, teacherBox.Text,
                                     readStart(), readEnd(), orderedDays, rem);
                    Toast.Show("Class added!", "success");
                }
                else
                {
                    existing.Name = nameBox.Text.Trim();
                    existing.Room = roomBox.Text.Trim();
                    existing.Teacher = teacherBox.Text.Trim();
                    existing.StartTime = readStart();
                    existing.EndTime = readEnd();
                    existing.Days = orderedDays;
                    existing.ReminderMin = rem;
                    ClassService.Update(existing);
                    Toast.Show("Class updated!", "success");
                }
                Close();
            }, 38, 13, 20);

            var footer = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            footer.Children.Add(cancel);
            footer.Children.Add(save);

            Body.Children.Add(g1);
            Body.Children.Add(UI.Spacer(12));
            Body.Children.Add(g2);
            Body.Children.Add(UI.Spacer(12));
            Body.Children.Add(g3);
            Body.Children.Add(UI.Spacer(12));
            Body.Children.Add(UI.Field("Class Days *", daysPanel));
            Body.Children.Add(UI.Spacer(18));
            Body.Children.Add(footer);
        }
    }

    // ─────────────────────────────────────────────────────────────
    //  ProfileDialog — avatar grid + name + university
    // ─────────────────────────────────────────────────────────────
    public class ProfileDialog : ModalWindow
    {
        private static readonly string[] Avatars =
            { "🎓", "💻", "📚", "🌟", "🧑", "👔", "👩", "🦊", "🦁", "🌞", "🦋", "🐉", "🎯", "🚀", "🏆", "🌸" };

        public ProfileDialog()
            : base("👤", "Edit Profile", "Personalise your StudyMate experience", 440)
        {
            string chosen = SettingsService.UserAvatar;

            var grid = new UniformGrid { Columns = 8 };
            var cells = new List<Border>();
            foreach (var av in Avatars)
            {
                bool sel = av == chosen;
                var lbl = UI.Text(av, 17, false, Theme.TextMain, emoji: true);
                lbl.HorizontalAlignment = HorizontalAlignment.Center;
                var cell = new Border
                {
                    Width = 40, Height = 40,
                    CornerRadius = new CornerRadius(20),
                    Margin = new Thickness(3),
                    Cursor = Cursors.Hand,
                    Background = Theme.B(sel ? Theme.Green50 : Theme.Surface),
                    BorderBrush = Theme.B(sel ? Theme.Green600 : Theme.Border),
                    BorderThickness = new Thickness(sel ? 2.5 : 2),
                    Child = lbl
                };
                string a = av;
                cell.MouseLeftButtonUp += (s, e) =>
                {
                    e.Handled = true;
                    chosen = a;
                    foreach (var other in cells)
                    {
                        other.BorderBrush = Theme.B(Theme.Border);
                        other.BorderThickness = new Thickness(2);
                        other.Background = Theme.B(Theme.Surface);
                    }
                    cell.BorderBrush = Theme.B(Theme.Green600);
                    cell.BorderThickness = new Thickness(2.5);
                    cell.Background = Theme.B(Theme.Green50);
                };
                cells.Add(cell);
                grid.Children.Add(cell);
            }

            var nameBox = UI.Input(40); nameBox.Text = SettingsService.UserName;
            var uniBox = UI.Input(40); uniBox.Text = SettingsService.UserUni;

            var cancel = UI.GhostBtn("Cancel", () => Close(), 38, 13, 18);
            cancel.Margin = new Thickness(0, 0, 8, 0);
            var save = UI.PrimaryBtn("💾 Save Profile", () =>
            {
                if (string.IsNullOrWhiteSpace(nameBox.Text))
                {
                    ConfirmDialog.Error(this, "Display name cannot be empty.");
                    return;
                }
                SettingsService.SaveProfile(nameBox.Text, uniBox.Text, chosen);
                Toast.Show("Profile saved!", "success");
                Close();
            }, 38, 13, 20);

            var footer = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            footer.Children.Add(cancel);
            footer.Children.Add(save);

            Body.Children.Add(UI.Field("Choose Avatar", grid));
            Body.Children.Add(UI.Spacer(14));
            Body.Children.Add(UI.Field("Display Name *", nameBox));
            Body.Children.Add(UI.Spacer(12));
            Body.Children.Add(UI.Field("University / Institution", uniBox));
            Body.Children.Add(UI.Spacer(18));
            Body.Children.Add(footer);
        }
    }

    // ─────────────────────────────────────────────────────────────
    //  AlertsDialog — pending tasks at a glance
    // ─────────────────────────────────────────────────────────────
    public class AlertsDialog : ModalWindow
    {
        public AlertsDialog()
            : base("🔔", "Reminders & Alerts", "Your pending tasks at a glance", 420)
        {
            var pending = TaskService.GetAll("pending");
            if (pending.Count == 0)
            {
                var empty = UI.VBox(10,
                    UI.Text("✅", 44, false, Theme.Green600, emoji: true),
                    UI.Text("No pending tasks!", 15, true, Theme.TextMain));
                foreach (UIElement c in empty.Children)
                    if (c is FrameworkElement fe) fe.HorizontalAlignment = HorizontalAlignment.Center;
                empty.Margin = new Thickness(0, 12, 0, 12);
                Body.Children.Add(empty);
            }
            else
            {
                var list = new StackPanel();
                foreach (var t in pending.Take(6))
                {
                    var row = UI.MakeGrid(cols: "auto,*,auto");
                    var dot = UI.Text(Theme.PriorityIcon(t.Priority), 11, false, Theme.TextMain, emoji: true);
                    dot.Margin = new Thickness(0, 0, 8, 0);
                    row.Children.Add(UI.At(dot, 0, 0));
                    row.Children.Add(UI.At(UI.Text(t.Title, 13, false, Theme.TextMain, emoji: true), 0, 1));
                    string dateStr = FormatDate(t.DueDate);
                    row.Children.Add(UI.At(UI.Badge($"📅 {dateStr}", Theme.Surface2, Theme.TextSub, null, 10.5), 0, 2));
                    var card = UI.Card(row, padding: new Thickness(12, 9, 12, 9));
                    card.Margin = new Thickness(0, 0, 0, 6);
                    list.Children.Add(card);
                }
                Body.Children.Add(list);
                if (pending.Count > 6)
                    Body.Children.Add(UI.Text($"+ {pending.Count - 6} more pending…", 11, false, Theme.TextSub));
            }

            Body.Children.Add(UI.Spacer(14));
            var close = UI.PrimaryBtn("Close", () => Close(), 38, 13, 24);
            close.HorizontalAlignment = HorizontalAlignment.Right;
            Body.Children.Add(close);
        }

        public static string FormatDate(string yyyyMMdd)
        {
            if (DateTime.TryParseExact(yyyyMMdd ?? "", "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var d))
                return d.ToString("dd MMM", CultureInfo.InvariantCulture);
            return "—";
        }
    }

    // ─────────────────────────────────────────────────────────────
    //  RoutinesDialog — morning/day/night tabs, add with icon picker
    // ─────────────────────────────────────────────────────────────
    public class RoutinesDialog : ModalWindow
    {
        private static readonly string[] Icons =
            { "📗", "✏️", "🎯", "📖", "📝", "🏃", "💧", "🍎", "🎵", "🖥️", "📋", "🔍", "🎸", "💊", "☕", "🧘", "📐", "🚀" };

        private string _period;
        private string _chosenIcon = "📗";
        private readonly ContentControl _listHost = new();
        private readonly ContentControl _progressHost = new();
        private readonly List<(string period, Border pill, TextBlock label)> _tabs = new();

        public RoutinesDialog(string initialPeriod = null)
            : base("📚", "Daily Routines", "Build consistent study habits", 520)
        {
            _period = initialPeriod ?? RoutineService.CurrentPeriod();

            // ── Tabs ──
            var tabRow = new UniformGrid { Columns = 3 };
            foreach (var p in new[] { "morning", "day", "night" })
            {
                var lbl = UI.Text($"{RoutineService.PeriodIcon(p)} {RoutineService.PeriodTitle(p)}", 13, true,
                                  Theme.TextSub, emoji: true);
                lbl.HorizontalAlignment = HorizontalAlignment.Center;
                var pill = new Border
                {
                    Height = 44,
                    CornerRadius = new CornerRadius(10),
                    Margin = new Thickness(3),
                    Cursor = Cursors.Hand,
                    Child = lbl
                };
                string pp = p;
                pill.MouseLeftButtonUp += (s, e) => { e.Handled = true; _period = pp; Reload(); };
                _tabs.Add((p, pill, lbl));
                tabRow.Children.Add(pill);
            }
            var tabWrap = new Border
            {
                Background = Theme.B(Theme.Surface2),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(3),
                Child = tabRow
            };

            // ── Add form ──
            var iconGrid = new UniformGrid { Columns = 9 };
            var iconCells = new List<Border>();
            foreach (var ic in Icons)
            {
                bool sel = ic == _chosenIcon;
                var lbl = UI.Text(ic, 15, false, Theme.TextMain, emoji: true);
                lbl.HorizontalAlignment = HorizontalAlignment.Center;
                var cell = new Border
                {
                    Width = 34, Height = 34,
                    CornerRadius = new CornerRadius(8),
                    Margin = new Thickness(2),
                    Cursor = Cursors.Hand,
                    Background = Theme.B(sel ? Theme.Green50 : Theme.Surface),
                    BorderBrush = Theme.B(sel ? Theme.Green600 : Theme.Border),
                    BorderThickness = new Thickness(sel ? 2.5 : 1),
                    Child = lbl
                };
                string icon = ic;
                cell.MouseLeftButtonUp += (s, e) =>
                {
                    e.Handled = true;
                    _chosenIcon = icon;
                    foreach (var other in iconCells)
                    {
                        other.BorderBrush = Theme.B(Theme.Border);
                        other.BorderThickness = new Thickness(1);
                        other.Background = Theme.B(Theme.Surface);
                    }
                    cell.BorderBrush = Theme.B(Theme.Green600);
                    cell.BorderThickness = new Thickness(2.5);
                    cell.Background = Theme.B(Theme.Green50);
                };
                iconCells.Add(cell);
                iconGrid.Children.Add(cell);
            }

            var nameBox = UI.Input(38);
            var addBtn = UI.PrimaryBtn("Add Routine ✓", () =>
            {
                if (string.IsNullOrWhiteSpace(nameBox.Text))
                {
                    ConfirmDialog.Error(this, "Routine name cannot be empty.");
                    return;
                }
                RoutineService.Add(_period, $"{_chosenIcon} {nameBox.Text.Trim()}");
                nameBox.Text = "";
                Toast.Show("Routine added!", "success");
                Reload();
            }, 38, 13, 18);

            var addRow = UI.MakeGrid(cols: "*,10,auto");
            addRow.Children.Add(UI.At(nameBox, 0, 0));
            addRow.Children.Add(UI.At(addBtn, 0, 2));

            var addForm = new Border
            {
                Background = Theme.B(Theme.Dark ? "#0f172a" : "#f8fafc"),
                BorderBrush = Theme.B(Theme.Border),
                BorderThickness = new Thickness(1.5),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(12, 10, 12, 12),
                Child = UI.VBox(8,
                    UI.SectionLabel("New Routine"),
                    iconGrid,
                    addRow)
            };

            var doneBtn = UI.PrimaryBtn("Done ✓", () => Close(), 44, 14, 24);

            Body.Children.Add(tabWrap);
            Body.Children.Add(UI.Spacer(12));
            Body.Children.Add(_progressHost);
            Body.Children.Add(UI.Spacer(10));
            var scroll = UI.Scroll(_listHost);
            scroll.MaxHeight = 210;
            Body.Children.Add(scroll);
            Body.Children.Add(UI.Spacer(12));
            Body.Children.Add(addForm);
            Body.Children.Add(UI.Spacer(14));
            Body.Children.Add(doneBtn);

            Reload();
        }

        private void Reload()
        {
            // tab styles
            foreach (var (p, pill, label) in _tabs)
            {
                bool active = p == _period;
                pill.Background = active ? Theme.B(Theme.Blue) : System.Windows.Media.Brushes.Transparent;
                label.Foreground = Theme.B(active ? "#ffffff" : Theme.TextSub);
            }

            var pr = RoutineService.GetProgress(_period);
            _progressHost.Content = UI.VBox(6,
                UI.Text(pr.Total == 0 ? "No routines yet" : $"{pr.Done} / {pr.Total} done today", 11, true, Theme.TextSub),
                UI.Progress(pr.Pct, 7));

            var list = new StackPanel();
            var items = RoutineService.GetPeriod(_period);
            if (items.Count == 0)
            {
                var empty = UI.Text("🌿 No routines yet. Add one below.", 12.5, false, Theme.TextSub, emoji: true);
                empty.HorizontalAlignment = HorizontalAlignment.Center;
                empty.Margin = new Thickness(0, 16, 0, 16);
                list.Children.Add(empty);
            }
            foreach (var r in items)
            {
                var row = UI.MakeGrid(cols: "auto,*,auto");
                var check = MakeCheck(r.DoneToday, () => { RoutineService.Toggle(r.Id); Reload(); });
                check.Margin = new Thickness(0, 0, 10, 0);
                row.Children.Add(UI.At(check, 0, 0));

                var txt = UI.Text(r.Text, 13, false,
                    r.DoneToday ? Theme.TextMuted : Theme.TextMain, emoji: true);
                if (r.DoneToday) txt.TextDecorations = TextDecorations.Strikethrough;
                row.Children.Add(UI.At(txt, 0, 1));

                var del = UI.IconBtn("✕", () =>
                {
                    if (ConfirmDialog.AskDelete(this, "this routine"))
                    { RoutineService.Delete(r.Id); Reload(); }
                }, 24, "Delete routine", 11);
                row.Children.Add(UI.At(del, 0, 2));

                var card = UI.Card(row, padding: new Thickness(12, 9, 8, 9));
                card.Margin = new Thickness(0, 0, 6, 6);
                list.Children.Add(card);
            }
            _listHost.Content = list;
        }

        /// <summary>Green circular check toggle used by routine rows.</summary>
        public static Border MakeCheck(bool done, Action onToggle, double size = 22)
        {
            var mark = UI.Text("✓", size * 0.55, true, done ? "#ffffff" : Theme.Green600);
            mark.HorizontalAlignment = HorizontalAlignment.Center;
            if (!done) mark.Visibility = Visibility.Hidden;

            var circle = new Border
            {
                Width = size, Height = size,
                CornerRadius = new CornerRadius(size / 2),
                Cursor = Cursors.Hand,
                Background = done ? Theme.B(Theme.Green600) : System.Windows.Media.Brushes.Transparent,
                BorderBrush = Theme.B(Theme.Green600),
                BorderThickness = new Thickness(2),
                VerticalAlignment = VerticalAlignment.Center,
                Child = mark,
                ToolTip = done ? "Mark as not done" : "Mark as done"
            };
            circle.MouseEnter += (s, e) => { if (!done) { circle.Background = Theme.B(Theme.Green600); mark.Visibility = Visibility.Visible; mark.Foreground = Theme.B("#ffffff"); } };
            circle.MouseLeave += (s, e) => { if (!done) { circle.Background = System.Windows.Media.Brushes.Transparent; mark.Visibility = Visibility.Hidden; } };
            circle.MouseLeftButtonUp += (s, e) => { e.Handled = true; onToggle?.Invoke(); };
            return circle;
        }
    }
}
