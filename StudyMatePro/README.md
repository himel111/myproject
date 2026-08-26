# 🎓 StudyMate Pro — C# / WPF Edition (v2.0.0)

Student Productivity Hub — Tasks · Notes · Class Routine · Calendar · Daily Habits.
**Pure C# (.NET 8 + WPF). Zero NuGet packages. Zero Python. বাংলা fully supported.**

---

## ✅ Requirements

- **Windows 10 / 11**
- **.NET 8 SDK** → https://dotnet.microsoft.com/download/dotnet/8.0
  (install the **SDK**, not just the runtime)

Check it:

```
dotnet --version
```

Should print `8.x.x`.

---

## ▶️ Run (VS Code)

1. Open this folder in VS Code (`File → Open Folder → StudyMatePro`)
2. Open the terminal (`Ctrl + ~`)
3. Run:

```
dotnet run
```

That's it. First run takes a few seconds (build), then the welcome screen appears → **🚀 Start App**.

## 📦 Build a standalone .exe (optional)

```
dotnet publish -c Release -r win-x64 --self-contained false
```

Exe will be at:
`bin\Release\net8.0-windows\win-x64\publish\StudyMatePro.exe`

---

## 💾 Where is my data?

Everything is saved automatically to a JSON file **next to the app**:

```
data/studymate.json        ← all tasks, notes, classes, routines, settings
backups/                   ← created by 🗄️ Backup button (and before every import)
studymate.log              ← error log (only if something goes wrong)
```

No database installation needed. Copy `data/studymate.json` to move your data to another PC.

---

## ⌨️ Keyboard Shortcuts

| Shortcut | Action |
|---|---|
| `Ctrl + N` | New Task |
| `Ctrl + Shift + N` | New Note |
| `Ctrl + D` | Toggle Dark / Light mode |
| `Ctrl + 1…5` | Switch tabs (Tasks / Classes / Notes / Calendar / Settings) |
| `Esc` | Close any dialog |

---

## ✨ Features

- **Tasks** — priorities (🔴🟡🟢), categories, due date+time, recurring days, overdue detection, undo-toast on complete
- **Notes** — 7 colors, pin, live search (বাংলা supported), 1.5 s auto-save while editing
- **Class Routine** — weekly timetable grid (8 AM–8 PM) *and* list view, 🔔 reminders X minutes before class
- **Calendar** — month view, tasks per day, add task pre-filled with the selected date
- **Daily Routines** — 🌅 Morning / ☀️ Day / 🌙 Night habits, auto-reset every day, progress tracking
- **Sidebar & Week Panel** — live stats, filters, next-7-days preview
- **Settings** — Light/Dark theme, font size, profile (16 avatars), categories, Export JSON/CSV, Import, Backup

## 🗂️ Project Structure

```
StudyMatePro/
├── StudyMatePro.csproj      ← .NET 8 WPF project (no packages)
├── Program.cs               ← entry point + welcome screen
├── Core/
│   ├── Models.cs            ← data models
│   ├── Db.cs                ← JSON persistence, backup, import/export
│   └── Services.cs          ← Task/Note/Class/Routine/Settings services + event bus
└── UI/
    ├── Theme.cs             ← light/dark palette
    ├── UIHelpers.cs         ← reusable UI builders
    ├── Toast.cs             ← toasts + modal base + confirm dialogs
    ├── Dialogs.cs           ← Task/Note/Class/Profile/Alerts/Routines dialogs
    ├── Shell.cs             ← TopBar, AlertBanner, Sidebar, WeekPanel
    ├── Pages.cs             ← Tasks/Notes/Classes/Calendar/Routines/Settings pages
    └── MainWindow.cs        ← layout, shortcuts, reminders, event wiring
```

---

*StudyMate Pro v2.0.0 — made for students, by students 💚*
