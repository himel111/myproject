using System.Globalization;
using System.Text;

namespace StudyMatePro.Core
{
    // ─────────────────────────────────────────────────────────────
    //  Bus — application-wide event hub
    //  Service mutates data → emits signal → UI refreshes itself.
    // ─────────────────────────────────────────────────────────────
    public static class Bus
    {
        public static event Action TaskChanged;
        public static event Action NoteChanged;
        public static event Action RoutineChanged;
        public static event Action ClassChanged;
        public static event Action ProfileChanged;
        public static event Action<string> ThemeChanged;
        public static event Action<int> FontChanged;

        public static void EmitTaskChanged() => TaskChanged?.Invoke();
        public static void EmitNoteChanged() => NoteChanged?.Invoke();
        public static void EmitRoutineChanged() => RoutineChanged?.Invoke();
        public static void EmitClassChanged() => ClassChanged?.Invoke();
        public static void EmitProfileChanged() => ProfileChanged?.Invoke();
        public static void EmitThemeChanged(string theme) => ThemeChanged?.Invoke(theme);
        public static void EmitFontChanged(int size) => FontChanged?.Invoke(size);
    }

    // ─────────────────────────────────────────────────────────────
    //  TaskService
    // ─────────────────────────────────────────────────────────────
    public static class TaskService
    {
        private static int PriorityRank(string p) => p switch
        {
            "high" => 0, "medium" => 1, _ => 2
        };

        public static List<TaskItem> GetAll(string statusFilter = "", string priorityFilter = "")
        {
            IEnumerable<TaskItem> q = Db.Data.Tasks;
            if (!string.IsNullOrEmpty(statusFilter)) q = q.Where(t => t.Status == statusFilter);
            if (!string.IsNullOrEmpty(priorityFilter)) q = q.Where(t => t.Priority == priorityFilter);
            return q.OrderBy(t => PriorityRank(t.Priority))
                    .ThenBy(t => string.IsNullOrEmpty(t.DueDate) ? "9999-99-99" : t.DueDate)
                    .ThenBy(t => t.DueTime)
                    .ToList();
        }

        public static List<TaskItem> GetByDate(string yyyyMMdd) =>
            Db.Data.Tasks.Where(t => t.DueDate == yyyyMMdd)
                         .OrderBy(t => PriorityRank(t.Priority))
                         .ThenBy(t => t.DueTime)
                         .ToList();

        public static TaskItem GetById(int id) => Db.Data.Tasks.FirstOrDefault(t => t.Id == id);

        public static TaskStats GetStats()
        {
            var all = Db.Data.Tasks;
            var today = DateTime.Today.ToString("yyyy-MM-dd");
            return new TaskStats
            {
                Total = all.Count,
                Completed = all.Count(t => t.IsDone),
                Pending = all.Count(t => !t.IsDone),
                Today = all.Count(t => t.DueDate == today),
                Overdue = all.Count(t => t.IsOverdue),
                Upcoming = all.Count(t => !t.IsDone && string.Compare(t.DueDate, today, StringComparison.Ordinal) > 0),
                High = all.Count(t => !t.IsDone && t.Priority == "high")
            };
        }

        public static TaskItem Add(string title, string description, string priority,
                                   string dueDate, string dueTime, int categoryId,
                                   bool isRecurring = false, List<string> recurDays = null)
        {
            var now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            var t = new TaskItem
            {
                Id = Db.Data.NextTaskId++,
                Title = title.Trim(),
                Description = description?.Trim() ?? "",
                Priority = priority,
                Status = "pending",
                DueDate = dueDate,
                DueTime = dueTime,
                CategoryId = categoryId,
                IsRecurring = isRecurring,
                RecurDays = recurDays ?? new List<string>(),
                CreatedAt = now,
                UpdatedAt = now
            };
            Db.Data.Tasks.Add(t);
            Db.Save();
            Bus.EmitTaskChanged();
            return t;
        }

        public static void Update(TaskItem t)
        {
            t.UpdatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            Db.Save();
            Bus.EmitTaskChanged();
        }

        public static void Complete(int id)
        {
            var t = GetById(id);
            if (t == null) return;
            t.Status = "completed";
            t.CompletedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            Db.Save();
            Bus.EmitTaskChanged();
        }

        public static void Uncomplete(int id)
        {
            var t = GetById(id);
            if (t == null) return;
            t.Status = "pending";
            t.CompletedAt = "";
            Db.Save();
            Bus.EmitTaskChanged();
        }

        public static void Delete(int id)
        {
            Db.Data.Tasks.RemoveAll(t => t.Id == id);
            Db.Save();
            Bus.EmitTaskChanged();
        }

        public static int ClearCompleted()
        {
            int n = Db.Data.Tasks.RemoveAll(t => t.IsDone);
            if (n > 0) { Db.Save(); Bus.EmitTaskChanged(); }
            return n;
        }

        public static string ExportCsv()
        {
            var sb = new StringBuilder();
            sb.AppendLine("Id,Title,Priority,Status,DueDate,DueTime,Category,Description");
            foreach (var t in Db.Data.Tasks)
            {
                string cat = CategoryName(t.CategoryId);
                sb.AppendLine(string.Join(",",
                    t.Id, Csv(t.Title), t.Priority, t.Status, t.DueDate, t.DueTime,
                    Csv(cat), Csv(t.Description)));
            }
            return sb.ToString();
        }

        private static string Csv(string s) => "\"" + (s ?? "").Replace("\"", "\"\"").Replace("\r", " ").Replace("\n", " ") + "\"";

        public static string CategoryName(int id)
        {
            var c = Db.Data.Categories.FirstOrDefault(x => x.Id == id);
            return c == null ? "Other" : c.Name;
        }

        public static Category CategoryOf(int id) =>
            Db.Data.Categories.FirstOrDefault(x => x.Id == id)
            ?? new Category { Id = 0, Name = "Other", Color = "#6b7280", Icon = "📌" };
    }

    // ─────────────────────────────────────────────────────────────
    //  NoteService
    // ─────────────────────────────────────────────────────────────
    public static class NoteService
    {
        public static List<Note> GetAll(string search = "", int categoryId = 0)
        {
            IEnumerable<Note> q = Db.Data.Notes;
            if (categoryId > 0) q = q.Where(n => n.CategoryId == categoryId);
            if (!string.IsNullOrWhiteSpace(search))
            {
                string s = search.Trim();
                q = q.Where(n =>
                    (n.Title ?? "").Contains(s, StringComparison.OrdinalIgnoreCase) ||
                    (n.Content ?? "").Contains(s, StringComparison.OrdinalIgnoreCase));
            }
            return q.OrderByDescending(n => n.IsPinned)
                    .ThenByDescending(n => n.UpdatedAt)
                    .ToList();
        }

        public static Note GetById(int id) => Db.Data.Notes.FirstOrDefault(n => n.Id == id);

        public static Note Add(string title, string content, int categoryId, string color)
        {
            var now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            var n = new Note
            {
                Id = Db.Data.NextNoteId++,
                Title = title.Trim(),
                Content = content ?? "",
                CategoryId = categoryId,
                Color = color,
                CreatedAt = now,
                UpdatedAt = now
            };
            Db.Data.Notes.Add(n);
            Db.Save();
            Bus.EmitNoteChanged();
            return n;
        }

        public static void Update(Note n, bool emit = true)
        {
            n.UpdatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            Db.Save();
            if (emit) Bus.EmitNoteChanged();
        }

        public static void Delete(int id)
        {
            Db.Data.Notes.RemoveAll(n => n.Id == id);
            Db.Save();
            Bus.EmitNoteChanged();
        }
    }

    // ─────────────────────────────────────────────────────────────
    //  ClassService
    // ─────────────────────────────────────────────────────────────
    public static class ClassService
    {
        public static readonly string[] DayOrder = { "Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat" };

        private static readonly string[] Palette =
            { "#dbeafe", "#dcfce7", "#fef9c3", "#fce7f3", "#f3e8ff", "#ffe4e6", "#ecfdf5", "#eff6ff" };
        private static readonly string[] PaletteFg =
            { "#1d4ed8", "#15803d", "#a16207", "#9d174d", "#7e22ce", "#be123c", "#065f46", "#1e40af" };

        public static (string bg, string fg) CourseColor(int index)
        {
            int i = ((index % Palette.Length) + Palette.Length) % Palette.Length;
            return (Palette[i], PaletteFg[i]);
        }

        public static List<ClassRoutine> GetAll() =>
            Db.Data.Classes.OrderBy(c => c.StartTime).ToList();

        public static ClassRoutine GetById(int id) => Db.Data.Classes.FirstOrDefault(c => c.Id == id);

        public static ClassRoutine Add(string name, string room, string teacher,
                                       string startTime, string endTime,
                                       List<string> days, int reminderMin)
        {
            var c = new ClassRoutine
            {
                Id = Db.Data.NextClassId++,
                Name = name.Trim(),
                Room = room?.Trim() ?? "",
                Teacher = teacher?.Trim() ?? "",
                StartTime = startTime,
                EndTime = endTime,
                Days = days ?? new List<string>(),
                ReminderMin = reminderMin,
                Color = Palette[(Db.Data.Classes.Count) % Palette.Length]
            };
            Db.Data.Classes.Add(c);
            Db.Save();
            Bus.EmitClassChanged();
            return c;
        }

        public static void Update(ClassRoutine c)
        {
            Db.Save();
            Bus.EmitClassChanged();
        }

        public static void Delete(int id)
        {
            Db.Data.Classes.RemoveAll(c => c.Id == id);
            Db.Save();
            Bus.EmitClassChanged();
        }

        /// <summary>Returns classes starting within their reminder window right now: (name, minutesLeft, id).</summary>
        public static List<(string Name, int Minutes, int Id)> CheckReminders()
        {
            var result = new List<(string, int, int)>();
            string today = DateTime.Now.DayOfWeek switch
            {
                DayOfWeek.Sunday => "Sun", DayOfWeek.Monday => "Mon", DayOfWeek.Tuesday => "Tue",
                DayOfWeek.Wednesday => "Wed", DayOfWeek.Thursday => "Thu",
                DayOfWeek.Friday => "Fri", _ => "Sat"
            };
            var now = DateTime.Now;
            foreach (var c in Db.Data.Classes)
            {
                if (!c.Days.Contains(today)) continue;
                if (!TimeSpan.TryParseExact(c.StartTime, "hh\\:mm", CultureInfo.InvariantCulture, out var st))
                    continue;
                var start = DateTime.Today.Add(st);
                double minutes = (start - now).TotalMinutes;
                if (minutes > 0 && minutes <= c.ReminderMin)
                    result.Add((c.Name, (int)Math.Ceiling(minutes), c.Id));
            }
            return result;
        }

        /// <summary>"14:30" → "2:30 PM"</summary>
        public static string To12h(string hhmm)
        {
            if (!TimeSpan.TryParseExact(hhmm ?? "", "hh\\:mm", CultureInfo.InvariantCulture, out var t))
                return hhmm ?? "";
            int h = t.Hours % 12; if (h == 0) h = 12;
            string ampm = t.Hours < 12 ? "AM" : "PM";
            return $"{h}:{t.Minutes:00} {ampm}";
        }
    }

    // ─────────────────────────────────────────────────────────────
    //  RoutineService
    // ─────────────────────────────────────────────────────────────
    public static class RoutineService
    {
        /// <summary>Reset done_today when the date changes (called on every read).</summary>
        public static void EnsureDailyReset()
        {
            string today = DateTime.Today.ToString("yyyy-MM-dd");
            bool changed = false;
            foreach (var r in Db.Data.Routines)
            {
                if (r.LastReset != today)
                {
                    r.DoneToday = false;
                    r.LastReset = today;
                    changed = true;
                }
            }
            if (changed) Db.Save();
        }

        public static List<DailyRoutine> GetPeriod(string period)
        {
            EnsureDailyReset();
            return Db.Data.Routines.Where(r => r.Period == period).OrderBy(r => r.Id).ToList();
        }

        public static RoutineProgress GetProgress(string period)
        {
            var list = GetPeriod(period);
            return new RoutineProgress { Done = list.Count(r => r.DoneToday), Total = list.Count };
        }

        public static RoutineProgress GetAllProgress()
        {
            EnsureDailyReset();
            return new RoutineProgress
            {
                Done = Db.Data.Routines.Count(r => r.DoneToday),
                Total = Db.Data.Routines.Count
            };
        }

        public static DailyRoutine Add(string period, string text)
        {
            var r = new DailyRoutine
            {
                Id = Db.Data.NextRoutineId++,
                Period = period,
                Text = text.Trim(),
                DoneToday = false,
                LastReset = DateTime.Today.ToString("yyyy-MM-dd")
            };
            Db.Data.Routines.Add(r);
            Db.Save();
            Bus.EmitRoutineChanged();
            return r;
        }

        public static void Toggle(int id)
        {
            var r = Db.Data.Routines.FirstOrDefault(x => x.Id == id);
            if (r == null) return;
            r.DoneToday = !r.DoneToday;
            r.LastReset = DateTime.Today.ToString("yyyy-MM-dd");
            Db.Save();
            Bus.EmitRoutineChanged();
        }

        public static void Delete(int id)
        {
            Db.Data.Routines.RemoveAll(r => r.Id == id);
            Db.Save();
            Bus.EmitRoutineChanged();
        }

        /// <summary>Current period by clock: 5–12 morning, 12–18 day, otherwise night.</summary>
        public static string CurrentPeriod()
        {
            int h = DateTime.Now.Hour;
            if (h >= 5 && h < 12) return "morning";
            if (h >= 12 && h < 18) return "day";
            return "night";
        }

        public static string PeriodIcon(string period) => period switch
        {
            "morning" => "🌅", "day" => "☀️", _ => "🌙"
        };

        public static string PeriodTitle(string period) => period switch
        {
            "morning" => "Morning", "day" => "Day", _ => "Night"
        };
    }

    // ─────────────────────────────────────────────────────────────
    //  SettingsService
    // ─────────────────────────────────────────────────────────────
    public static class SettingsService
    {
        public static string Theme
        {
            get => Db.Data.Settings.Theme;
            set
            {
                Db.Data.Settings.Theme = value;
                Db.Save();
                Bus.EmitThemeChanged(value);
            }
        }

        public static int FontSize
        {
            get => Db.Data.Settings.FontSize;
            set
            {
                Db.Data.Settings.FontSize = value;
                Db.Save();
                Bus.EmitFontChanged(value);
            }
        }

        public static string UserName => Db.Data.Settings.UserName;
        public static string UserUni => Db.Data.Settings.UserUni;
        public static string UserAvatar => Db.Data.Settings.UserAvatar;

        public static bool NotificationsEnabled
        {
            get => Db.Data.Settings.NotificationsEnabled;
            set { Db.Data.Settings.NotificationsEnabled = value; Db.Save(); }
        }

        public static void SaveProfile(string name, string uni, string avatar)
        {
            Db.Data.Settings.UserName = string.IsNullOrWhiteSpace(name) ? "Student" : name.Trim();
            Db.Data.Settings.UserUni = string.IsNullOrWhiteSpace(uni) ? "Your University" : uni.Trim();
            Db.Data.Settings.UserAvatar = string.IsNullOrEmpty(avatar) ? "🎓" : avatar;
            Db.Save();
            Bus.EmitProfileChanged();
        }

        public static Category AddCategory(string name)
        {
            string[] colors = { "#3b82f6", "#059669", "#d97706", "#dc2626", "#7e22ce", "#0d9488" };
            var c = new Category
            {
                Id = Db.Data.NextCategoryId++,
                Name = name.Trim(),
                Color = colors[Db.Data.Categories.Count % colors.Length],
                Icon = "📁"
            };
            Db.Data.Categories.Add(c);
            Db.Save();
            return c;
        }
    }
}
