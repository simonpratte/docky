# Docky

Windows 11 desktop app: user-created, customizable app docks placed anywhere on the desktop. C# / .NET 8 / WPF. Tray-only.

## Before doing anything
1. **`SPEC.md`** — the PRD. Requirements (FR-x), architecture, code style (§10), boundaries (§13). SPEC.md wins over everything else.
2. **`tasks/plan.md`** — implementation plan and **agent protocol** (how to pick up, verify, and hand off work). Follow it.
3. **`tasks/todo.md`** — current task status + session log. Read the latest log entries; update status and append a log entry in every working session.

Work proceeds one task at a time, in dependency order, from todo.md. Do not start work that isn't a task there; if something new is needed, add a task per the protocol in plan.md.

## Key boundaries (full list in SPEC.md §13)
- `Docky.Core` must stay free of WPF/Win32 references; all P/Invoke lives in `Docky.Interop`.
- Verify Win32 APIs against learn.microsoft.com before implementing.
- Ask before adding NuGet packages beyond H.NotifyIcon.Wpf, CommunityToolkit.Mvvm, xunit.
- `dotnet build` (zero warnings) + `dotnet test` must pass before marking any task done.

## Commands
```powershell
dotnet build Docky.sln
dotnet run --project src/Docky.App
dotnet test
```
