using System.IO;
using System.Text.Json;

namespace StudyMatePro.Core
{
    // ─────────────────────────────────────────────────────────────
    //  Db — JSON file store (data/studymate.json)
    //  Auto-creates default categories & routines on first launch.
    // ─────────────────────────────────────────────────────────────
    public static class Db
    {
        public static AppData Data { get; private set; } = new();

        public static string BaseDir => AppContext.BaseDirectory;
        public static string DataDir => Path.Combine(BaseDir, "data");
        public static string DataFile => Path.Combine(DataDir, "studymate.json");
        public static string BackupDir => Path.Combine(BaseDir, "backups");
        public static string LogFile => Path.Combine(BaseDir, "studymate.log");

        private static readonly JsonSerializerOptions JsonOpts = new()
        {
            WriteIndented = true,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        public static void Load()
        {
            try
            {
                Directory.CreateDirectory(DataDir);
                if (File.Exists(DataFile))
                {
                    var json = File.ReadAllText(DataFile);
                    Data = JsonSerializer.Deserialize<AppData>(json, JsonOpts) ?? new AppData();
                }
                else
                {
                    Data = new AppData();
                }
            }
            catch (Exception ex)
            {
                LogError("Db.Load", ex);
                Data = new AppData();
            }

            SeedDefaults();
            Save();
        }

        public static void Save()
        {
            try
            {
                Directory.CreateDirectory(DataDir);
                File.WriteAllText(DataFile, JsonSerializer.Serialize(Data, JsonOpts));
            }
            catch (Exception ex)
            {
                LogError("Db.Save", ex);
            }
        }

        /// <summary>Writes backups/backup_yyyyMMdd_HHmmss.json — returns the file path ("" on failure).</summary>
        public static string Backup()
        {
            try
            {
                Directory.CreateDirectory(BackupDir);
                var path = Path.Combine(BackupDir, $"backup_{DateTime.Now:yyyyMMdd_HHmmss}.json");
                File.WriteAllText(path, JsonSerializer.Serialize(Data, JsonOpts));
                return path;
            }
            catch (Exception ex)
            {
                LogError("Db.Backup", ex);
                return "";
            }
        }

        public static string ExportJson() => JsonSerializer.Serialize(Data, JsonOpts);

        public static bool ImportJson(string json)
        {
            try
            {
                var incoming = JsonSerializer.Deserialize<AppData>(json, JsonOpts);
                if (incoming == null) return false;
                Data = incoming;
                SeedDefaults();
                Save();
                return true;
            }
            catch (Exception ex)
            {
                LogError("Db.ImportJson", ex);
                return false;
            }
        }

        public static void LogError(string where, Exception ex)
        {
            try
            {
                File.AppendAllText(LogFile,
                    $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {where}: {ex}\n");
            }
            catch { /* logging must never crash the app */ }
        }

        // ── First-launch defaults ────────────────────────────────
        private static void SeedDefaults()
        {
            if (Data.Categories.Count == 0)
            {
                AddCat("Study", "#3b82f6", "📚");
                AddCat("Personal", "#059669", "🏠");
                AddCat("Work", "#d97706", "💼");
                AddCat("Health", "#dc2626", "❤️");
                AddCat("Other", "#7e22ce", "📌");
            }

            if (Data.Routines.Count == 0)
            {
                AddRoutine("morning", "📗 Revise yesterday's notes");
                AddRoutine("morning", "🏃 Light exercise");
                AddRoutine("day", "📖 Study session (2 hrs)");
                AddRoutine("day", "💧 Drink enough water");
                AddRoutine("night", "📝 Plan tomorrow's tasks");
                AddRoutine("night", "📚 Reading before sleep");
            }
        }

        private static void AddCat(string name, string color, string icon)
        {
            Data.Categories.Add(new Category
            {
                Id = Data.NextCategoryId++,
                Name = name,
                Color = color,
                Icon = icon
            });
        }

        private static void AddRoutine(string period, string text)
        {
            Data.Routines.Add(new DailyRoutine
            {
                Id = Data.NextRoutineId++,
                Period = period,
                Text = text,
                DoneToday = false,
                LastReset = DateTime.Today.ToString("yyyy-MM-dd")
            });
        }
    }
}
