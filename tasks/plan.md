# Docky — Implementation Plan

**Source of truth for requirements:** [`SPEC.md`](../SPEC.md) (v0.2). This plan never restates requirements in full — task descriptions cite FR numbers. If this plan and SPEC.md disagree, SPEC.md wins; fix the plan.
**Source of truth for progress:** [`tasks/todo.md`](todo.md). This file describes *what and how*; todo.md tracks *status*.

---

## How to work this plan (agent protocol)

This plan is executed across many sessions by different agents. Every session follows the same loop:

1. **Orient:** Read `SPEC.md` §13 (Boundaries), this section, and `tasks/todo.md`. Check the session log at the bottom of todo.md for handoff notes from the previous session.
2. **Pick:** Take the first task in todo.md that is `[ ]` (open) and whose dependencies are all `[x]` (done). Don't skip ahead; don't start a task whose dependencies aren't done. Mark it `[~]` (in progress) with the date.
3. **Build:** Implement only that task's scope. Follow SPEC.md §10 code style and §13 boundaries. If the task reveals a problem with the plan or the spec, stop and surface it (note it in the session log and ask the user) rather than silently deviating.
4. **Verify:** Run the task's verification steps exactly as written. A task is not done until every acceptance criterion is demonstrably met — "builds without errors" is never sufficient on its own.
5. **Record:** Mark the task `[x]` in todo.md with the date. Append a session log entry: what was done, anything surprising, what the next agent should know. If you made a decision the spec left open, record it under "Decisions" in todo.md.
6. **Checkpoint:** If the task completed a phase, run the phase checkpoint (below) before marking the checkpoint row done.

**Rules that survive context loss:**
- One task in progress at a time. If you find a stale `[~]` from a previous session, verify what actually exists in the code before continuing it — trust the code, not the marker.
- Never reorder or renumber tasks. Add new tasks with a letter suffix (e.g., `T1.4b`) and a note in the session log explaining why.
- `dotnet build` (zero warnings) and `dotnet test` must pass before any task is marked done.
- Win32/COM APIs: verify signatures and behavior against learn.microsoft.com before implementing (SPEC §13 "Always").

---

## Dependency graph

```
Phase 0 (skeleton)      T0.1 ─→ T0.2 ─→ T0.3 ─→ T0.4 ─→ [CP-A]
                                                  │
Phase 1 (launcher)        ┌───────────────────────┘
                        T1.1 ─→ T1.2 ─→ T1.3
                          │               │
                          └→ T1.4 ─→ T1.5 ┴→ T1.6 ─→ T1.7 ─→ T1.8 ─→ [CP-B]
                                                                │
Phase 2 (customization)   ┌─────────────────────────────────────┘
                        T2.1 ─→ T2.2
                          ├───→ T2.3
                          └───→ T2.4 ─→ T2.5
                        T2.6 (after T2.1) ──────────→ [CP-C]
                                                        │
Phase 3 (running apps)  T3.1 ─→ T3.2 ─→ T3.3 ─→ T3.4 ─→ T3.5 ─→ [CP-D]
                                                                  │
Phase 4 (polish/Win10)  T4.1 … T4.5 (mostly parallel) ──────────→ [CP-E = v1]
```

Phases are strictly sequential at checkpoints; tasks inside a phase follow the arrows above.

---

## Phase 0 — Skeleton (SPEC milestone M0)

### T0.1 — Solution scaffold
**Depends on:** —
**Goal:** Empty but correctly-shaped solution matching SPEC §7.
**Scope:** `Docky.sln`; projects `Docky.App` (WPF, net8.0-windows), `Docky.Core` (net8.0, no UI refs), `Docky.Interop` (net8.0-windows), `Docky.Core.Tests`, `Docky.Interop.Tests` (xunit). `Directory.Build.props` with nullable enabled + `TreatWarningsAsErrors`. `.gitignore`, `git init`, initial commit.
**Acceptance criteria:**
- `dotnet build Docky.sln` succeeds with zero warnings.
- `dotnet test` runs (placeholder test passes).
- `Docky.Core.csproj` references no WPF/WinForms/Interop assemblies.
**Verify:** Run both commands; open the csproj files and confirm reference rules.

### T0.2 — Tray-only application shell
**Depends on:** T0.1
**Goal:** Docky runs as a tray app with no taskbar presence (FR-28, FR-31).
**Scope:** App startup without a main window; tray icon (H.NotifyIcon.Wpf — the only new dependency, pre-approved in SPEC §13) with menu: New dock (stub), Edit mode (stub), Settings (stub), Pause (stub), Exit. Single-instance via named mutex; second launch signals the first and exits. Placeholder app icon in `assets/`.
**Acceptance criteria:**
- Launching shows a tray icon and **no** taskbar button or visible window.
- Exit cleanly removes the icon and ends the process.
- Launching a second instance does not create a second tray icon.
**Verify:** Run the exe; inspect taskbar and tray; launch twice; check Task Manager for single process; exit and confirm process ends.

### T0.3 — Dock window shell
**Depends on:** T0.2
**Goal:** One hardcoded, empty, styled dock visible on the desktop.
**Scope:** `DockWindow`: borderless, transparent background, per-pixel alpha, dark industrial styling (theme resources in `Theming/`, no inline colors), rounded-corner surface, fixed hardcoded position/size. `ShowInTaskbar=false`, excluded from Alt-Tab (WS_EX_TOOLWINDOW), `ShowActivated=false` and no focus stealing (FR-27). Tray "Pause" now hides/shows dock windows.
**Acceptance criteria:**
- A styled empty dock renders over the wallpaper; clicking it does not take focus from the active app.
- Dock absent from Alt-Tab and taskbar.
- Pause toggles dock visibility.
**Verify:** Run; Alt-Tab while dock visible; type in Notepad, click the dock, confirm typing continues into Notepad.

### T0.4 — Config store + persisted dock position
**Depends on:** T0.3
**Goal:** Vertical slice of persistence: dock position survives restart (FR-32, FR-33).
**Scope:** Core models (`DockConfig`, `AppConfig`) with `schemaVersion`; JSON store in `%APPDATA%\Docky\` (`config.json`, `docks/*.json`); atomic write (temp + rename); corrupt-file → backup + defaults; migration hook (no-op migration v1→v1 wired). DockWindow reads position from config; a temporary "move mode" (e.g., tray toggle enabling window drag) writes it back. Unit tests: round-trip, corruption recovery, atomicity (no partial file), migration dispatch.
**Acceptance criteria:**
- Move dock → quit → relaunch → dock reappears at the same position.
- Truncate `docks/*.json` mid-file by hand → app starts with defaults and a `.bak` exists; no crash.
- All Core tests pass.
**Verify:** Manual move/restart cycle; manual corruption test; `dotnet test`.

### CP-A — Phase 0 checkpoint
M0 "done when" (SPEC §12): tray-only app shows a styled empty dock that survives restart. Run the full T0.2–T0.4 verifications fresh, from a clean `%APPDATA%\Docky` (delete it first). Record result in todo.md session log.

---

## Phase 1 — Launcher (SPEC milestone M1)

### T1.1 — Items render and launch (apps)
**Depends on:** T0.4
**Goal:** First end-to-end launch: a pinned exe shows its real icon and opens on click (FR-7, FR-9, FR-11).
**Scope:** `DockItem` model (type, target, displayName, custom icon override slot) in Core; items hand-edited into the dock JSON for now. Icon extraction for exe/lnk via `IShellItemImageFactory` in Interop (background thread, cached to memory). Item visuals: icon at configured size, tooltip with name (FR-10), hover highlight (basic). Single left-click launches via `ShellExecuteEx`.
**Acceptance criteria:**
- A dock JSON listing notepad.exe and a .lnk shows both with correct icons.
- Clicking launches the app; dock does not take focus.
- Icon extraction does not block the UI thread (no visible hitch with 10 items).
**Verify:** Hand-edit config with 3+ items incl. a .lnk; click each; drag the window around during icon load to check for hitching.

### T1.2 — All item types + context menu
**Depends on:** T1.1
**Goal:** Files, folders, and URLs work; items have a context menu (FR-7, FR-11).
**Scope:** Launch behavior per type through `ShellExecuteEx` (folder → Explorer, URL → default browser, file → default app). URL favicon fetch (async, cached on disk, fallback glyph) — the only permitted network call (SPEC §13). Context menu: Open, Open as administrator (apps only, `runas`), Open file location, Properties, Remove. Middle-click = plain Open.
**Acceptance criteria:**
- One dock containing all four types: each opens correctly.
- URL shows favicon (or clean fallback when offline).
- "Open as administrator" triggers UAC for an app item; menu entry absent on file/folder/URL.
**Verify:** Build the four-type dock; test each item and each menu entry; test favicon offline (disconnect network).

### T1.3 — Add items by drag-and-drop and paste
**Depends on:** T1.2
**Goal:** No more hand-editing JSON: items arrive by drop or paste (FR-6).
**Scope:** Drop handling on dock windows: files/folders/.lnk/.exe from Explorer; URL drags from a browser (text/uri-list + HTML formats); plain-text path or URL paste (Ctrl+V while dock under cursor or via context menu "Paste item"). Type inference (exe vs file vs folder vs URL) in Core with unit tests. Drop inserts at drop position; persists immediately.
**Acceptance criteria:**
- Dragging an exe, a folder, a document, and a URL from Edge/Chrome each creates the right item type with icon, at the drop index.
- Pasting `https://…` and a file path creates correct items.
- Type-inference unit tests cover edge cases (UNC path, .lnk to folder, url with query string).
**Verify:** Perform the four drops + two pastes; restart and confirm persistence; `dotnet test`.

### T1.4 — Edit mode, reorder, dividers
**Depends on:** T1.1
**Goal:** Locked docks launch; unlocked docks rearrange (FR-8, edit/lock from SPEC §3).
**Scope:** Global edit-mode toggle (tray) + per-dock lock override. In edit mode: drag items to reorder (with insertion indicator), drag off to remove (with confirm), context menu "Add divider"; dividers render per default style and are drag-reorderable/removable. In locked mode none of this is possible. Visual affordance that edit mode is active (e.g., subtle dashed border) + "+" button stub (opens file picker → add app/file).
**Acceptance criteria:**
- Reorder persists across restart; dividers behave as items in ordering.
- In locked mode, drag does nothing and items only launch.
- Drag-off shows a confirmation before removal.
**Verify:** Full reorder/divider/remove cycle in edit mode; repeat attempts in locked mode; restart check.

### T1.5 — Dock positioning, multi-monitor, snapping
**Depends on:** T1.4
**Goal:** Docks live exactly where the user puts them, on any monitor, reliably (FR-2, FR-3).
**Scope:** Drag dock by its background in edit mode (replaces T0.4 temp move mode). Positions stored monitor-relative (monitor ID + offset). Edge snapping to screen edges and other docks with configurable on/off (global setting, default on). Missing-monitor policy: relocate to primary, restore when monitor returns. React to display-change events at runtime.
**Acceptance criteria:**
- Dock placed on secondary monitor returns there after restart.
- Unplugging the secondary moves its docks to primary; replugging restores them (live, no restart).
- Snapping engages within threshold and can be disabled.
**Verify:** Two-monitor manual pass incl. unplug/replug; snap/no-snap toggle test. (If the session machine has one monitor, simulate via Windows display settings resolution changes and note the limitation in the log.)

### T1.6 — Sizing modes and alignment
**Depends on:** T1.4
**Goal:** Auto-fit, percentage, and fixed sizing per FR-4, including the deferred overflow decision.
**Scope:** Per-dock main-axis sizing: auto-fit / percentage-of-monitor / fixed px; cross axis always content-derived. Item alignment in non-auto modes (start/center/end/space-between). Edge-drag resize in edit mode for fixed mode. Percentage recomputed on resolution/DPI change. **Resolve the SPEC open decision:** overflow behavior for fixed/percentage docks — implement clip-with-overflow-indicator (recommended: simpler, no scroll-capture issues on a desktop surface) unless the user has said otherwise; record the decision in todo.md *and update SPEC.md*.
**Acceptance criteria:**
- A 100%-width horizontal dock spans its monitor and re-spans after a resolution change.
- Fixed dock resizes by edge drag in edit mode only; value persists.
- Each alignment option visibly works; overflow behaves per the recorded decision.
**Verify:** Cycle all three modes × alignments on one dock; resolution-change test; restart persistence.

### T1.7 — Multiple docks
**Depends on:** T1.5, T1.6
**Goal:** Full dock lifecycle from UI (FR-1).
**Scope:** Tray → New dock (spawns near cursor, in edit mode, with empty-state hint "Drag an app here" per SPEC §5). Dock context menu: Rename, Duplicate (items + style), Delete (confirm). Each dock = own JSON file; deletion archives the file to `docks/trash/` rather than hard-deleting (SPEC §13: never lose user docks).
**Acceptance criteria:**
- Create 3 docks, rename, duplicate, delete one — all reflected after restart.
- Deleted dock's JSON exists in `docks/trash/`.
- Empty dock shows the teaching hint; hint disappears once an item is added.
**Verify:** Full lifecycle pass + restart + filesystem check.

### T1.8 — Per-monitor DPI pass
**Depends on:** T1.7
**Goal:** Crisp rendering and stable layout at any DPI mix (FR-5).
**Scope:** PerMonitorV2 manifest; audit icon rendering (request shell icons at physical pixel size), dock sizing math, and position math under DPI change; fix hit-testing and snap thresholds in DIPs.
**Acceptance criteria:**
- Moving a dock between 100% and 150% monitors keeps icons crisp (no blur) and dock proportions correct.
- Changing a monitor's scale with the app running doesn't misplace or mis-size docks.
**Verify:** Manual pass with mixed-DPI setup or by changing scale on one monitor; screenshot zoom to check icon crispness.

### CP-B — Phase 1 checkpoint
M1 "done when": daily-drivable launcher. Fresh-profile run: build a real dock (browser, editor, two folders, two URLs) entirely through the UI, restart, use it for real. All unit tests green. Ask the user to start daily-driving it and file friction notes in todo.md.

---

## Phase 2 — Customization (SPEC milestone M2)

### T2.1 — Per-dock style system
**Depends on:** CP-B
**Goal:** The style model exists end-to-end: config → live visuals (FR-17 solid mode, FR-18–FR-22, FR-10 labels).
**Scope:** `DockStyle` model in Core (background color+opacity, border color/thickness 0–4/opacity, corner radius, icon size 16–96, gap presets compact/cozy/spacious + fine value, padding, divider style, labels on/off, hover mode enum). All dock visuals bind to it; changes apply live. JSON edits hot-reload OR are picked up via the model — no restart needed once T2.4's editor lands.
**Acceptance criteria:**
- Two docks with different styles render differently, simultaneously, per their JSON.
- Every FR-17..22 property visibly affects rendering; unit tests cover style (de)serialization incl. unknown-property tolerance.
**Verify:** Construct two contrasting style JSONs; visual pass against each property; `dotnet test`.

### T2.2 — Blur/acrylic backdrop
**Depends on:** T2.1
**Goal:** Win11 system-backdrop blur as a background option (FR-17, SPEC §8).
**Scope:** `DWMWA_SYSTEMBACKDROP_TYPE` path in Interop behind an OS-version gate; on Win10, option falls back to translucent solid (the undocumented Win10 acrylic is **out of scope** here — it's T4.3's experimental flag). Blur composes correctly with corner radius and border.
**Acceptance criteria:**
- On Win11: blur backdrop shows desktop content blurred behind the dock; corners stay rounded.
- Selecting blur in config on Win10 renders the documented fallback, no crash.
**Verify:** Visual pass on the dev machine (Win11); Win10 check deferred to T4.3 but the gate logic unit-tested now.

### T2.3 — Hover feedback modes (highlight / magnify / none)
**Depends on:** T2.1
**Goal:** FR-23 complete, including the signature magnification.
**Scope:** Per-dock hover mode. Highlight: ≤150 ms background/glow. Magnify: hovered icon scales with falloff to neighbors, grows toward the dock's free edge, scale factor + speed adjustable in style model; smooth (60 fps target) over fast. None: zero motion. Reduce-motion (system setting) forces magnify→highlight. Magnification must not change the dock window's position and must keep hit-targets aligned with visuals.
**Acceptance criteria:**
- All three modes selectable per dock and behave as specced; magnify is smooth with 10+ items (no dropped-frame stutter visible).
- With Windows reduce-motion on, magnify dock uses highlight.
- Clicking during magnification hits the intended item every time (10/10 manual attempts).
**Verify:** Visual pass per mode; reduce-motion toggle test; rapid hover-and-click accuracy test.

### T2.4 — Settings window
**Depends on:** T2.1
**Goal:** The one conventional window: general settings + per-dock style editor with live preview (FR-29).
**Scope:** Dark industrial settings window (theme resources, keyboard-navigable): General (start-with-Windows toggle *wired in T4.4 — render disabled with tooltip until then*, snapping on/off, check-for-updates stub), Docks list (rename/delete/duplicate parity with context menus), Style editor for the selected dock — every T2.1 property with curated controls (presets + one fine-tune control per SPEC §5), changes applying live to the real dock. Opens from tray; second-instance launch focuses it (FR-31).
**Acceptance criteria:**
- Every style property editable from UI; edits visible on the actual dock immediately; persisted.
- Window fully operable by keyboard (tab order, arrows on sliders).
- No other window in the app shows in taskbar; settings window itself MAY show while open.
**Verify:** Edit each property from the UI watching the live dock; keyboard-only walkthrough; restart persistence.

### T2.5 — Style presets
**Depends on:** T2.4
**Goal:** FR-24: shippable and user-saved themes.
**Scope:** Preset = named `DockStyle` JSON in `assets/presets/` (shipped, read-only) and `%APPDATA%\Docky\presets\` (user). Settings: apply preset to dock, save current dock style as preset, delete user preset. Ship 3 presets: e.g. "Forge" (sharp, near-black, thin border), "Slate" (rounded, blurred), "Wire" (minimal, no background).
**Acceptance criteria:**
- Applying each shipped preset transforms a dock in one click; saving + applying a user preset round-trips exactly.
- Shipped presets not deletable from UI; user presets are.
**Verify:** Apply/save/delete cycle; file inspection; restart.

### T2.6 — Layering modes + auto-hide
**Depends on:** T2.1
**Goal:** FR-25–FR-27 complete: desktop-pinned / always-on-top / normal, plus auto-hide.
**Scope:** Per-dock layering: always-on-top (WS_EX_TOPMOST), normal, desktop-pinned (HWND_BOTTOM reassertion on z-order events — **no WorkerW reparenting**, SPEC §6/§14). Auto-hide toggle orthogonal: fade/slide out after N s idle or on window overlap; reveal on hover at location within 150 ms with slim hint; never steals focus on reveal. Settings + context menu exposure.
**Acceptance criteria:**
- Desktop-pinned dock stays under app windows, survives Show Desktop (Win+D) visible, and doesn't flicker above windows during normal use (10-min usage observation).
- Always-on-top dock floats over a maximized window.
- Auto-hide hides per trigger and reveals on hover without activating the dock (focused app keeps focus).
**Verify:** Per-mode manual pass incl. Win+D, maximized-window overlap, 10-min flicker watch; focus check via typing in another app during reveal.

### CP-C — Phase 2 checkpoint
M2 "done when": a dock can be made to match the industrial aesthetic without touching JSON. Build one "showcase" dock per shipped preset using only the UI; screenshot each into `assets/screenshots/` for later release material. User reviews look & feel before Phase 3.

---

## Phase 3 — Running apps (SPEC milestone M3) — *highest-risk phase, see SPEC §14*

### T3.1 — Window tracking service
**Depends on:** CP-C
**Goal:** Docky knows, event-driven, what taskbar-eligible windows exist (FR-15 partial, FR-16).
**Scope:** Interop: initial `EnumWindows` sweep + `SetWinEventHook` (create/destroy/show/hide/foreground/minimize) feeding a Core `WindowRegistry` (pure, unit-testable) via an interface. Taskbar-eligibility filter (visible, unowned or owner-invisible, not WS_EX_TOOLWINDOW, cloaked-UWP handling). Marshal to dispatcher; no polling >1 Hz.
**Acceptance criteria:**
- Interop smoke test: launch notepad → registry gains it <250 ms; close → removed <250 ms.
- Filter excludes tray flyouts/tooltips and Docky's own windows; includes a UWP app (e.g., Calculator).
- Core registry logic fully unit-tested with fake events.
**Verify:** `dotnet test` + smoke test; manual log-dump comparison against Task Manager's app list.

### T3.2 — Window↔pin matching
**Depends on:** T3.1
**Goal:** FR-15 matching chain: AUMID → exe path → heuristic.
**Scope:** Interop: AUMID via window property store / `GetApplicationUserModelId`; process image path (with access-denied fallback). Core: pure matcher with priority chain + heuristics (lnk target resolution, path normalization, case/8.3 handling); extensive unit tests with recorded real-world fixtures (Chrome, Store app, elevated app, java-style host).
**Acceptance criteria:**
- Matcher unit tests cover: lnk→exe, packaged app by AUMID, same exe two pins (first wins, deterministic), elevated process (no crash, heuristic fallback), unmatched → null.
- Live: pinned Edge/Chrome and a pinned Store app both match their windows.
**Verify:** `dotnet test`; live pass with 5 representative pinned apps noted in the session log.

### T3.3 — Running indicators
**Depends on:** T3.2
**Goal:** FR-12: pinned running apps show it.
**Scope:** Understated indicator (themed dot/bar per dock style, position adapts to dock orientation); updates within 250 ms of window create/destroy; multi-window = same single indicator (count shown in tooltip).
**Acceptance criteria:**
- Open/close a pinned app: indicator appears/disappears <250 ms, in all hover modes incl. during magnification.
- Indicator styling follows the dock's accent/theme, looks right at 16 px and 96 px icons.
**Verify:** Open/close cycle on 3 apps; visual check at min/max icon size.

### T3.4 — Click-to-focus and window cycling
**Depends on:** T3.3
**Goal:** FR-13 complete.
**Scope:** Left-click on running pinned app: restore+foreground its window (`SetForegroundWindow` with thread-input-attach workaround, minimized-restore). Multiple windows: repeat clicks cycle; context menu lists windows (title + thumbnail optional later) for direct pick. Middle-click: always new instance. Not-running: launches as before.
**Acceptance criteria:**
- Click focuses an open minimized window 10/10 times (the SetForegroundWindow risk from SPEC §14 — if <10/10, task is NOT done).
- Two Notepad windows: clicks alternate between them; context menu picks directly.
- Middle-click opens a new instance even while running.
**Verify:** The 10/10 focus drill; two-window cycle drill; middle-click check.

### T3.5 — Running-apps section
**Depends on:** T3.4
**Goal:** FR-14: opt-in per-dock section showing un-pinned running apps.
**Scope:** Per-dock toggle; section after an auto-divider; ordered by launch time; window icon for unmatched apps; disappears on close; right-click → "Pin to this dock" converts to a pinned item in place. Interacts correctly with sizing modes (auto-fit grows; fixed obeys overflow rule).
**Acceptance criteria:**
- With toggle on: launching any normal app adds it to the section; closing removes it; pin-in-place persists it as a real item after restart.
- With toggle off (default): nothing appears.
- A fixed-size dock with running section overflows per the T1.6 decision.
**Verify:** Toggle on/off passes; pin-from-running + restart; overflow check.

### CP-D — Phase 3 checkpoint
M3 "done when": pinned Chrome shows a dot when open, clicking focuses it, unpinned running apps appear. Plus a half-day real-usage soak by the user with taskbar still visible; collect mismatches/misses in todo.md before Phase 4.

---

## Phase 4 — Polish & Win10 (SPEC milestone M4)

### T4.1 — Motion & reduce-motion audit
**Depends on:** CP-D
**Scope:** Audit every animation against SPEC §5 (100–150 ms, ease-out; magnify exempted but opt-in); add missing transitions (edit-mode enter/exit, item add/remove, auto-hide reveal); verify reduce-motion disables all of it.
**AC / verify:** Animation inventory documented in session log; reduce-motion pass shows zero animation everywhere.

### T4.2 — DPI & monitor edge-case hardening
**Depends on:** CP-D
**Scope:** Stress: scale change live, resolution change, monitor unplug/replug mid-edit, sleep/resume, RDP session. Fix what breaks.
**AC / verify:** Documented pass of each scenario without crash, misplacement, or blur; corrupted-state recovery confirmed.

### T4.3 — Windows 10 pass
**Depends on:** CP-D
**Scope:** Full manual checklist on a Win10 VM (1809+): every Phase 0–3 feature. Win10 acrylic via `SetWindowCompositionAttribute` behind an "experimental" settings flag (SPEC §8) — timebox: if flaky beyond a day, document as limitation and ship the solid fallback only (pre-approved by SPEC §8).
**AC / verify:** Checklist results in session log; degradations documented in a `docs/win10-limitations.md`; no crashes Win10-side.

### T4.4 — Start with Windows + remaining settings
**Depends on:** CP-D
**Scope:** `Run`-key registry toggle (off by default), wire the disabled T2.4 toggle; "Pause Docky" finalized; first-run experience (fresh profile → one starter dock with the teaching hint, near a sensible default position).
**AC / verify:** Toggle on → reboot (or sign-out/in) → Docky running; toggle off → it doesn't; fresh `%APPDATA%` first-run shows starter dock.

### T4.5 — Stability & footprint pass
**Depends on:** T4.1–T4.4
**Scope:** Idle RAM < 80 MB, idle CPU ≈ 0% (SPEC §6) measured over 30 min with 3 docks + running section on; fix leaks (icon cache bounds, event-hook lifetime, GC of closed-window entries); 48-h soak on the dev machine.
**AC / verify:** Task Manager / dotnet-counters numbers recorded in session log; soak completes without crash, leak trend, or stuck indicator.

### CP-E — v1 checkpoint
M4 "done when": the author uses Docky full-time with the Windows taskbar set to auto-hide. Hand the build to the user; v1 is done when they say it sticks. Phase 5 (packaging: installer, winget, auto-update — SPEC M5) gets planned **only after** CP-E, in a new planning session.

---

## Standing risks to watch (from SPEC §14)
Agents should re-read these before starting T2.6 (z-order), T3.1–T3.2 (tracking/matching), T3.4 (foreground), T4.3 (Win10 acrylic). When a risk materializes, log it in todo.md "Decisions/Notes" with the mitigation taken.
