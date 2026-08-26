using System.Globalization;

namespace StudyMatePro.Core
{
    // ─────────────────────────────────────────────────────────────
    //  Data models  (StudyMate Pro v2.0 — C# / .NET 8 edition)
    // ─────────────────────────────────────────────────────────────

    public class TaskItem
    {
        public int Id { get; set; }
        public string Title { get; set; } = "";
        public string Description { get; set; } = "";
        public string Priority { get; set; } = "medium";     // high | medium | low
        public string Status { get; set; } = "pending";      // pending | completed
        public string DueDate { get; set; } = "";            // yyyy-MM-dd
        public string DueTime { get; set; } = "";            // HH:mm (24h)
        public int CategoryId { get; set; } = 1;
        public bool IsRecurring { get; set; }
        public List<string> RecurDays { get; set; } = new(); // ["Mon","Wed"]
        public List<string> Tags { get; set; } = new();
        public string CreatedAt { get; set; } = "";
        public string UpdatedAt { get; set; } = "";
        public string CompletedAt { get; set; } = "";

        public bool IsDone => Status == "completed";

        public bool IsOverdue
        {
            get
            {
                if (IsDone || string.IsNullOrEmpty(DueDate)) return false;
                if (!DateTime.TryParseExact(DueDate, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                        DateTimeStyles.None, out var d)) return false;
                return d.Date < DateTime.Today;
            }
        }

        public bool IsToday => DueDate == DateTime.Today.ToString("yyyy-MM-dd");
    }

    public class Note
    {
        public int Id { get; set; }
        public string Title { get; set; } = "";
        public string Content { get; set; } = "";
        public int CategoryId { get; set; } = 1;
        public string Color { get; set; } = "#ffffff";
        public bool IsPinned { get; set; }
        public List<string> Tags { get; set; } = new();
        public string CreatedAt { get; set; } = "";
        public string UpdatedAt { get; set; } = "";
    }

    public class ClassRoutine
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string Room { get; set; } = "";
        public string Teacher { get; set; } = "";
        public string StartTime { get; set; } = "09:00";     // HH:mm 24h
        public string EndTime { get; set; } = "10:00";
        public List<string> Days { get; set; } = new();      // ["Mon","Wed","Fri"]
        public int ReminderMin { get; set; } = 15;
        public string Color { get; set; } = "#dbeafe";
    }

    public class DailyRoutine
    {
        public int Id { get; set; }
        public string Period { get; set; } = "morning";      // morning | day | night
        public string Text { get; set; } = "";               // "📗 Revise notes"
        public bool DoneToday { get; set; }
        public string LastReset { get; set; } = "";          // yyyy-MM-dd
    }

    public class Category
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string Color { get; set; } = "#059669";
        public string Icon { get; set; } = "📁";
    }

    public class AppSettings
    {
        public string Theme { get; set; } = "light";
        public int FontSize { get; set; } = 13;
        public string UserName { get; set; } = "Student";
        public string UserUni { get; set; } = "Your University";
        public string UserAvatar { get; set; } = "🎓";
        public bool NotificationsEnabled { get; set; } = true;
    }

    public class TaskStats
    {
        public int Total { get; set; }
        public int Completed { get; set; }
        public int Pending { get; set; }
        public int Today { get; set; }
        public int Overdue { get; set; }
        public int Upcoming { get; set; }
        public int High { get; set; }
        public int CompletionPct => Total == 0 ? 0 : (int)Math.Round(Completed * 100.0 / Total);
    }

    public class RoutineProgress
    {
        public int Done { get; set; }
        public int Total { get; set; }
        public int Pct => Total == 0 ? 0 : (int)Math.Round(Done * 100.0 / Total);
    }

    /// <summary>Root persisted object (single JSON document — replaces SQLite, zero dependencies).</summary>
    public class AppData
    {
        public int NextTaskId { get; set; } = 1;
        public int NextNoteId { get; set; } = 1;
        public int NextClassId { get; set; } = 1;
        public int NextRoutineId { get; set; } = 1;
        public int NextCategoryId { get; set; } = 1;

        public List<TaskItem> Tasks { get; set; } = new();
        public List<Note> Notes { get; set; } = new();
        public List<ClassRoutine> Classes { get; set; } = new();
        public List<DailyRoutine> Routines { get; set; } = new();
        public List<Category> Categories { get; set; } = new();
        public AppSettings Settings { get; set; } = new();
    }
}
