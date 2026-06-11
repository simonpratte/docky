# Docky — Product Requirements Document

**Version:** 0.2 · **Date:** 2026-06-11 · **Status:** Reviewed — sizing & magnification updated per feedback

---

## 1. Objective

Docky is a Windows desktop utility that lets users create any number of **docks** — small, beautiful launcher surfaces — and place them anywhere on their desktop. Each dock holds pinned apps, files, folders, and links, shows which apps are running, and is customizable in appearance and behavior.

Docky replaces the cluttered desktop-icons-everywhere workflow and complements (or partially replaces) the Windows taskbar, with a modern, industrial, dark-first aesthetic.

**Target user:** Windows power users and tinkerers who care about a clean, intentional desktop. Initially the author's personal machine; designed from day one so a public release (installer, updates) is a packaging step, not a rewrite.

## 2. Goals and Non-Goals

### Goals
- Multiple independent docks, freely positioned anywhere on any monitor.
- Pin **apps, files, folders, and URLs**; launch with one click.
- **Taskbar-like awareness:** running indicators on pinned items, click-to-focus, and display of un-pinned running apps.
- Deep per-dock visual customization (background, border, corners, dividers, icon size, spacing, orientation).
- Per-dock layering behavior (desktop-pinned, always-on-top, auto-hide).
- Lives in the **notification area (tray)** — no taskbar button, no visible main window.
- Simple, intentional UI. Dark mode by default. Modern industrial look.
- Windows 11 first-class; Windows 10 supported with graceful degradation (see §8).

### Non-Goals (v1)
- Genie/window-minimize animations (icon magnification IS in scope as an opt-in hover mode — see FR-23).
- Plugins, widgets, or third-party theme marketplace.
- System actions / shell command items (deferred; the item model must not preclude them).
- Taskbar *replacement* (Docky never hides or modifies the Windows taskbar).
- Cloud sync of configuration.
- macOS/Linux support.

## 3. Core Concepts

| Concept | Definition |
|---|---|
| **Dock** | A positioned surface on the desktop containing an ordered list of items and dividers. Has its own appearance + behavior settings. |
| **Dock item** | A pinned launchable: app (`.exe`/`.lnk`/packaged app), file, folder, or URL. |
| **Divider** | A visual separator between item groups within a dock. |
| **Running window** | A top-level, taskbar-eligible window tracked by Docky and matched to a pinned item when possible. |
| **Edit mode** | Per-dock toggle: unlocked docks can be moved, resized, and have items added/reordered; locked docks are click-to-launch only. |

## 4. Functional Requirements

### 4.1 Dock management
- **FR-1** Create, rename, duplicate, and delete docks from the tray menu or a dock's context menu.
- **FR-2** Drag a dock (in edit mode) to any position on any monitor; position persists across restarts, including monitor disconnect/reconnect (docks on a missing monitor relocate to the primary and restore when it returns).
- **FR-3** Optional edge snapping (screen edges and other docks) with a small magnetic threshold; can be disabled.
- **FR-4** Dock orientation: horizontal or vertical. Per-dock **sizing mode** along the main axis:
  - **Auto-fit** (default): size derives from content (icon size, spacing, item count).
  - **Percentage:** a percentage of the dock's monitor (e.g., 50% or 100% of screen width for a horizontal dock); recomputed on resolution/DPI change.
  - **Fixed:** an exact pixel length, also adjustable by dragging the dock's edge in edit mode.

  In percentage/fixed modes, items align within the dock (start / center / end / space-between); content that overflows the fixed length **clips to whole items with a "»" indicator** showing the hidden count on hover (decided 2026-06-11: no scrolling — a desktop surface shouldn't capture wheel input, and partial icons look broken). The cross axis always derives from icon size + padding.
- **FR-5** Per-monitor DPI aware: docks render crisply at any scale factor and survive DPI changes without restart.

### 4.2 Items
- **FR-6** Add items via: drag-and-drop onto a dock (files, folders, `.lnk`, `.exe`, URLs dragged from a browser), a "+" affordance in edit mode (file/app picker), and paste of a path/URL.
- **FR-7** Item types: **App** (exe/lnk/packaged app via AUMID), **File**, **Folder**, **URL**. Each opens with its Windows default behavior (folders → Explorer, URLs → default browser).
- **FR-8** Reorder via drag in edit mode; insert/remove dividers; remove items via context menu or drag-off.
- **FR-9** Icons are extracted automatically (shell icon / favicon for URLs) with manual override (choose any `.ico`/`.png`).
- **FR-10** Optional text labels per dock (off by default); tooltip with item name on hover.
- **FR-11** Launching: single left-click. Context menu offers Open, Open as administrator (apps), Open file location, Properties, Remove.

### 4.3 Running-app integration (taskbar-like)
- **FR-12** A pinned app that is running shows a **running indicator** (e.g., understated dot/bar consistent with the industrial aesthetic).
- **FR-13** Clicking a running pinned app **focuses/restores** its window instead of launching a new instance. If multiple windows: cycle on repeat clicks; context menu lists windows. Middle-click always launches a new instance.
- **FR-14** Each dock can opt in to a **"running apps" section**: un-pinned running apps appear there (after a divider), ordered by launch time, and disappear when closed. Right-click → "Pin to this dock."
- **FR-15** Window tracking covers classic Win32 apps and packaged (Store/UWP) apps. Matching priority: AppUserModelID → executable path → heuristic fallback. Unmatchable windows appear in the running section with their own icon.
- **FR-16** Closing a window updates indicators within ~250 ms; tracking must be event-driven (no polling loops > 1 Hz).

### 4.4 Customization (per dock)
- **FR-17** Background: solid color + opacity, or blur/acrylic backdrop (Win11: system backdrop; Win10: fallback, see §8).
- **FR-18** Border: color, thickness (0–4 px), opacity.
- **FR-19** Corner radius: 0 (sharp/industrial) to fully rounded.
- **FR-20** Icon size: 16–96 px, with live preview while adjusting.
- **FR-21** Spacing/padding: item gap and dock padding presets (compact / cozy / spacious) plus fine adjustment.
- **FR-22** Divider style: line color/thickness or blank gap.
- **FR-23** Hover feedback, per dock, one of three modes:
  - **Highlight** (subtle background/glow change, ≤ 150 ms),
  - **Magnify** (macOS-style: hovered icon scales up with falloff to its neighbors; scale factor and animation speed adjustable — smoothness over speed is acceptable here),
  - **None** (for users who prioritize zero motion/latency).

  Magnification grows icons toward the dock's free edge without shifting the dock's own position; respects the reduce-motion setting (falls back to Highlight).
- **FR-24** Dock-level style presets ("themes") shippable as JSON; user can save a dock's current style as a preset and apply it to other docks.

### 4.5 Layering & visibility (per dock)
- **FR-25** Each dock independently selects: **Desktop-pinned** (sits above wallpaper, below app windows; visible on Show Desktop), **Always-on-top**, or **Normal**.
- **FR-26** **Auto-hide** (orthogonal toggle): dock fades/slides out after N seconds of no interaction or when a window overlaps it; reveals on hover at its location (with a slim reveal hint) within 150 ms.
- **FR-27** Docks never steal focus when shown/revealed and never appear in Alt-Tab or the taskbar.

### 4.6 Application shell
- **FR-28** Docky runs as a tray-only app: tray icon with menu — New dock, Edit mode (global toggle), Settings, Pause Docky, Exit. No taskbar button at any time.
- **FR-29** Settings window (the only conventional window): general options (start with Windows, language, check-for-updates stub), dock list with per-dock settings, and style editor. Dark, industrial, keyboard-navigable.
- **FR-30** Start with Windows (off by default; toggle writes/removes a `Run` registry entry).
- **FR-31** Single instance enforced; launching the exe again focuses Settings.

### 4.7 Persistence
- **FR-32** All configuration in human-readable JSON under `%APPDATA%\Docky\` (`config.json` + `docks/*.json`). Written atomically (temp + rename); corrupted files are backed up and replaced with defaults rather than crashing.
- **FR-33** Config schema carries a version number from day one; loader migrates older versions forward.

## 5. UX & Visual Design Principles

- **Industrial modern:** restrained palette (near-black surfaces `#0E0F12`–`#1A1C20`, one accent), strong alignment grid, sharp-by-default corners with optional rounding, thin 1 px borders, monospace-flavored numerals in settings. No gradients-for-decoration, no skeuomorphism.
- **Dark mode is the default and the design target.** Light mode is out of scope for v1 (the customization system makes light *docks* possible; the Settings UI stays dark).
- **Designed with intent:** every surface has one obvious primary action; settings favor curated choices (presets + one fine-tune control) over walls of sliders; empty states teach ("Drag an app here").
- **Quiet by default:** docks should disappear into the desktop until needed — no badges, sounds, or notifications from Docky itself.
- Motion: 100–150 ms ease-out transitions where they communicate state (hover, reveal, edit-mode). Magnification (FR-23) is the one deliberate exception — it may be slower and springier because it's the product's signature interaction, but it stays opt-in. Respect Windows "reduce animations" setting everywhere.

## 6. Technical Architecture

**Stack: C# / .NET 8 (LTS), WPF, Win32 interop.** Rationale:
- The taskbar-like features (window enumeration, focus, event hooks, AUMID resolution, shell icon extraction) are raw Win32/COM territory — far simpler from .NET than through Electron/Tauri bridges.
- WPF gives per-pixel-alpha borderless windows, full custom drawing for the industrial look, mature tooling, and runs identically on Win10/Win11. WinUI 3 was rejected: transparent/borderless secondary windows and desktop-layer tricks remain painful there.
- Single self-contained publish (~80 MB) or framework-dependent (~5 MB); no web runtime in memory for an always-on utility. Target idle footprint: < 80 MB RAM, ~0% CPU.

**Key integration points (verify against current docs during implementation — source-driven):**

| Concern | Mechanism |
|---|---|
| Tray icon | `Shell_NotifyIcon` via `H.NotifyIcon.Wpf` |
| Window tracking | `SetWinEventHook` (foreground, create/destroy, minimize) + initial `EnumWindows` sweep filtered to taskbar-eligible windows |
| Pinned↔window matching | `GetApplicationUserModelId` / property store AUMID, then process image path |
| Focus/restore | `SetForegroundWindow` + `ShowWindow` (with the foreground-permission workaround) |
| Icons | `IShellItemImageFactory` (high-DPI shell icons), favicon fetch for URLs |
| Blur backdrop | Win11: `DwmSetWindowAttribute(DWMWA_SYSTEMBACKDROP_TYPE)`; Win10: undocumented `SetWindowCompositionAttribute` acrylic **behind a fallback flag** |
| Desktop-pinned layer | Keep dock at `HWND_BOTTOM` via z-order reassertion (no WorkerW reparenting — fragile across builds) |
| Launch | `ShellExecuteEx` (handles exe, lnk, files, folders, URLs, `runas` verb uniformly) |

**Process model:** one process, one UI thread; window-event callbacks marshaled onto the dispatcher; icon extraction and favicon fetch on background tasks.

## 7. Project Structure

```
docky/
├── SPEC.md
├── Docky.sln
├── src/
│   ├── Docky.App/            # WPF entry point, tray, dock windows, settings UI
│   │   ├── Docks/            # DockWindow, item views, edit-mode adorners
│   │   ├── Settings/         # Settings window, style editor
│   │   ├── Theming/          # Brushes, control styles, presets
│   │   └── Tray/
│   ├── Docky.Core/           # Pure logic: models, config store, matching, presets (no WPF refs)
│   └── Docky.Interop/        # All P/Invoke & COM: window tracking, icons, backdrop, shell
├── tests/
│   ├── Docky.Core.Tests/
│   └── Docky.Interop.Tests/  # Smoke tests, run on a real Windows session
└── assets/                   # App icon, preset JSONs
```

## 8. Windows 10 Support Policy

Win10 (1809+) is supported **where free, degraded where costly**:
- Works identically: docks, items, launching, tracking, layering, tray, settings.
- Degrades: acrylic blur → translucent solid color (Win10's acrylic API is undocumented/janky; offered behind an "experimental" toggle only).
- If a Win10-only bug requires > a day of work, it gets a documented limitation instead of a fix.

## 9. Commands

```powershell
dotnet build Docky.sln                                   # build
dotnet run --project src/Docky.App                       # run
dotnet test                                              # all tests
dotnet publish src/Docky.App -c Release -r win-x64 `
  -p:PublishSingleFile=true --self-contained             # distributable exe
```

## 10. Code Style

- .NET 8 / C# 12, nullable reference types **enabled**, `TreatWarningsAsErrors` on.
- `Docky.Core` has zero UI/interop dependencies — everything testable lives there.
- All P/Invoke confined to `Docky.Interop` with safe managed wrappers (no raw `IntPtr` leaks into App/Core).
- MVVM-lite in `Docky.App` (CommunityToolkit.Mvvm); no heavyweight frameworks (no Prism/ReactiveUI).
- XAML styling centralized in `Theming/`; no inline colors — everything references theme resources.
- File-scoped namespaces, `var` when the type is apparent, four-space indent. One class per file.

## 11. Testing Strategy

- **Unit (primary):** `Docky.Core` — config load/save/migration/corruption recovery, window↔item matching logic, preset application, layout math. Target: every non-trivial Core path covered.
- **Interop smoke tests:** run on a real session (not headless CI): enumerate windows, extract an icon, launch notepad and detect/focus/close it.
- **Manual checklist per milestone:** DPI change, monitor unplug, Show Desktop, Win10 VM pass, fresh-profile first run.
- TDD for all matching/config logic (bug → failing test → fix).
- CI (GitHub Actions, windows-latest): build + unit tests on every push; interop tests local-only until self-hosted runner exists.

## 12. Milestones

| | Scope | Done when |
|---|---|---|
| **M0 — Skeleton** | Solution structure, tray icon + menu, single hardcoded dock window with transparency, config load/save | Tray-only app shows a styled empty dock that survives restart |
| **M1 — Launcher** | Items (all 4 types), drag-drop add, reorder, dividers, icons, launch, edit/lock mode, multiple docks, positioning + snapping | Daily-drivable launcher replacing desktop shortcuts |
| **M2 — Customization** | Full §4.4 style system, presets, settings window, per-dock layering + auto-hide | A dock can be made to look like the industrial mockups without touching JSON |
| **M3 — Running apps** | Indicators, click-to-focus, multi-window cycling, running-apps section, AUMID matching | Pinned Chrome shows a dot when open; clicking focuses it; unpinned running apps appear |
| **M4 — Polish & Win10** | Animations, reduce-motion, DPI/monitor edge cases, Win10 pass, start-with-Windows, single-instance | Author uses Docky full-time with taskbar set to auto-hide |
| **M5 — Public packaging** *(post-v1)* | Installer (MSIX or Inno), winget manifest, auto-update, crash reporting | A stranger can install and update Docky |

## 13. Boundaries

**Always:**
- Keep `Docky.Core` free of WPF/Win32 references.
- Write config atomically; never lose user docks on crash or corrupt file.
- Verify Win32 API usage against official docs before implementing (source-driven).
- Respect per-monitor DPI and reduce-motion.

**Ask first:**
- Any new undocumented Windows API beyond the listed Win10 acrylic call.
- Adding any NuGet dependency beyond: H.NotifyIcon.Wpf, CommunityToolkit.Mvvm, xunit.
- Schema-breaking config changes after M1.
- Anything that hooks into or modifies the Windows taskbar/shell.

**Never:**
- Inject into other processes or use global keyboard/mouse hooks.
- Network calls except favicon fetch (and later, explicit update checks).
- Telemetry of any kind without opt-in.
- Admin elevation for normal operation.

## 14. Risks

| Risk | Impact | Mitigation |
|---|---|---|
| Window↔pin matching is heuristic (UWP, multi-process browsers, java apps) | Wrong/missing indicators | AUMID-first matching, fallback chain, "unmatched" still usable in running section; ship M3 after launcher is already useful |
| `SetForegroundWindow` restrictions | Click-to-focus silently fails | Known workarounds (thread input attach); test matrix in M3 |
| Desktop-pinned z-order fights with shell | Docks flicker or cover windows | Reassert `HWND_BOTTOM` on z-order change events; no WorkerW reparenting |
| Win10 acrylic instability | Visual glitches | Fallback to solid translucency; experimental flag |
| Scope creep in customization | M2 never ends | Preset-first design; every new knob needs a preset that uses it |

---

**Open decisions (resolve during M1):** *(none — overflow resolved 2026-06-11: clip whole items + "»" indicator, see FR-4)*
