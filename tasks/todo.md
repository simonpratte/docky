# Docky — Task Tracker

**Read first:** [`plan.md`](plan.md) — agent protocol, task details, acceptance criteria. [`SPEC.md`](../SPEC.md) — requirements.
**Status legend:** `[ ]` open · `[~]` in progress (add date + note) · `[x]` done (add date) · `[!]` blocked (explain in Notes)

Pick the first `[ ]` task whose dependencies are all `[x]`. One `[~]` at a time. Update this file in the same session as the work.

## Phase 0 — Skeleton
- [x] **T0.1** Solution scaffold *(deps: —)* — done 2026-06-11
- [x] **T0.2** Tray-only application shell *(deps: T0.1)* — done 2026-06-11 (Exit confirmed by user)
- [x] **T0.3** Dock window shell *(deps: T0.2)* — done 2026-06-11 (visuals + Pause confirmed by user)
- [x] **T0.4** Config store + persisted dock position *(deps: T0.3)* — done 2026-06-11
- [x] **CP-A** Phase 0 checkpoint — fresh-profile verification *(deps: T0.4)* — passed 2026-06-11

## Phase 1 — Launcher
- [x] **T1.1** Items render and launch (apps) *(deps: CP-A)* — done 2026-06-11 (user: icons crisp, hover smooth; border AA noted → tweak + M2 styling)
- [x] **T1.2** All item types + context menu *(deps: T1.1)* — done 2026-06-11 (user confirmed menu behavior after 2 dismiss fixes)
- [x] **T1.3** Add items by drag-and-drop and paste *(deps: T1.2)* — done 2026-06-11 (user did the 4 drops + 2 pastes; persistence + tests verified)
- [x] **T1.4** Edit mode, reorder, dividers *(deps: T1.1)* — done 2026-06-11 (user confirmed reorder, drag-off remove, "+", locked, tray indicator)
- [x] **T1.5** Dock positioning, multi-monitor, snapping *(deps: T1.4)* — done 2026-06-11 (restart + unplug/replug verified live on 2 monitors; snap drag = user spot-check)
- [x] **T1.6** Sizing modes and alignment *(deps: T1.4)* — done 2026-06-11 (user confirmed sizes + alignment + auto-fit greying)
- [x] **T1.7** Multiple docks *(deps: T1.5, T1.6)* — done 2026-06-12 (user confirmed full lifecycle; duplicate-offset fix after user report)
- [x] **T1.8** Per-monitor DPI pass *(deps: T1.7)* — done 2026-06-12 (user confirmed after 3 fix rounds: drag crossing, snap anchoring, scale-displacement guard)
- [~] **CP-B** Phase 1 checkpoint — daily-drivable launcher, user starts using it *(deps: T1.3, T1.8)* — 2026-06-12 fresh-profile pass done; user daily-driving, friction notes below

## Phase 2 — Customization
- [ ] **T2.1** Per-dock style system *(deps: CP-B)*
- [ ] **T2.2** Blur/acrylic backdrop (Win11) *(deps: T2.1)*
- [ ] **T2.3** Hover feedback modes: highlight / magnify / none *(deps: T2.1)*
- [ ] **T2.4** Settings window *(deps: T2.1)*
- [ ] **T2.5** Style presets *(deps: T2.4)*
- [ ] **T2.6** Layering modes + auto-hide *(deps: T2.1)*
- [ ] **CP-C** Phase 2 checkpoint — showcase docks, user look-&-feel review *(deps: T2.2, T2.3, T2.5, T2.6)*

## Phase 3 — Running apps (highest risk — re-read SPEC §14)
- [ ] **T3.1** Window tracking service *(deps: CP-C)*
- [ ] **T3.2** Window↔pin matching *(deps: T3.1)*
- [ ] **T3.3** Running indicators *(deps: T3.2)*
- [ ] **T3.4** Click-to-focus and window cycling *(deps: T3.3)*
- [ ] **T3.5** Running-apps section *(deps: T3.4)*
- [ ] **CP-D** Phase 3 checkpoint — half-day user soak *(deps: T3.5)*

## Phase 4 — Polish & Win10
- [ ] **T4.1** Motion & reduce-motion audit *(deps: CP-D)*
- [ ] **T4.2** DPI & monitor edge-case hardening *(deps: CP-D)*
- [ ] **T4.3** Windows 10 pass *(deps: CP-D)*
- [ ] **T4.4** Start with Windows + remaining settings *(deps: CP-D)*
- [ ] **T4.5** Stability & footprint pass *(deps: T4.1, T4.2, T4.3, T4.4)*
- [ ] **CP-E** v1 checkpoint — user daily-drives with taskbar auto-hidden *(deps: T4.5)*

## Phase 5 — Public packaging *(not planned yet — plan after CP-E)*

---

## Decisions
Record here any choice the spec left open, with date and rationale. Update SPEC.md when a decision changes it.

- **2026-06-11 (T1.3):** Paste-to-add is exposed via the dock background context menu only; literal Ctrl+V is impossible because dock windows are WS_EX_NOACTIVATE and never hold keyboard focus (FR-27 trade-off). Plan already allowed this ("or via context menu").
- **2026-06-11 (T1.3):** .lnk files are always classified as App items regardless of link target; ShellExecute launches them correctly either way.
- **2026-06-11 (T1.6, resolves SPEC open decision):** overflow in percentage/fixed docks = **clip to whole items + "»" indicator** (tooltip shows hidden count). Scroll rejected: a desktop surface shouldn't capture wheel input, partial icons look broken. SPEC.md FR-4/§12 updated.

## CP-B friction notes (daily driving)
User: add anything that annoys you while daily-driving here — however small. These seed Phase 2.

- *(none yet)*

## Notes / blockers
- **User request (2026-06-11):** docks must survive Show Desktop / Win+D (currently the raised desktop covers them; only refocusing an app brings them back). Covered by T2.6 desktop-pinned layering (HWND_BOTTOM reassertion) — treat as a priority within T2.6, and consider whether desktop-pinned should be the default layering.

---

## Session log
Newest entry on top. Format: `### YYYY-MM-DD — <agent/session>` then bullets: tasks touched, surprises, handoff notes.

### 2026-06-12 — CP-B fresh-profile verification (passed)
- Backed up the live profile, ran the M1 fresh-profile cycle robotically: first launch creates exactly one empty default dock bottom-center of the primary (1200,1302 / 160×74) with one dock json; clipboard → background menu → "Paste item" added notepad (dock auto-fit 160→120); restart persisted item + position; `dotnet test` 53/53 green. Profile restored afterwards — user's 3 docks back at their exact spots.
- CP-B is now `[~]`: the remaining gate is real usage. User builds/keeps their daily dock through the UI and files friction notes in the new "CP-B friction notes" section above. Mark CP-B done (and Phase 1 complete) once they're actively daily-driving without blockers; friction items become Phase 2 input.

### 2026-06-12 — T1.8 closed (user confirmed)
- User confirmed the 150% round-trip on their primary works. T1.8 → done. Phase 1 tasks complete; **next is CP-B** (fresh-profile checkpoint: user builds a real dock entirely through the UI — browser, editor, two folders, two URLs — restarts, and starts daily-driving; friction notes go in this file).

### 2026-06-12 — T1.8 primary-monitor verification (user report was pre-fix build)
- User reported the bottom-snapped main dock going partially behind the taskbar at 150% and not restoring at 100% — **on the PRIMARY monitor** (their Settings "display 2" = our `\\.\DISPLAY1`, the 2560×1440; Settings numbering ≠ GDI device names — gotcha for future agents). Their test ran on the build BEFORE the round-2 fixes; the stale 37px-up position was leftover session state (configs were intact — the displacement guard had protected them) and a restart self-healed it.
- Re-drilled the full cycle on the primary with instrumentation: at 150% docks sit flush above the now-taller taskbar (1257 = 1368−111, displaced=true), restore at 100% is byte-exact (1096/828, 1318). Event order on primary differs (DisplaySettingsChanged BEFORE WM_DPICHANGED, reverse of the secondary) — the fix handles both orders. No code changes needed this round.
- **Known limitation (by design, recorded):** positions are home-monitor DIP offsets, so a dock centered at 100% sits right-of-center at 150% (offset×1.5 while the work area's px width is fixed) — clamped on-screen, returns exactly. True "keep me bottom-center" needs edge/center anchoring semantics — candidates: fold into T2.6 (layering/positioning) or T4.2. Revisit if it bothers daily use.

### 2026-06-12 — T1.8 user-pass round 2: snap gaps + scale-change displacement
- **User report 1 (snapped docks drift apart on edit-mode exit):** RecomputeSize re-centered unconditionally. New `ShiftForResize`: an edge flush (≤2px) against a neighbor dock or the work-area edge stays anchored; otherwise center holds. Verified robotically: two bottom-snapped abutting docks stay glued through edit on/off, free docks still center.
- **User report 2 (lower-third docks vanish entering edit mode at 150%):** the recenter (and grip drag) wrote **WPF `Left`, whose DIP→px mapping is unreliable for layered windows on scaled monitors** — both now position in px via WindowGeometry. Rule going forward: NEVER write WPF Left/Top on dock windows; pixels only.
- **Found while drilling: scale changes corrupted stored positions** (configs came back with /1.5 fractions). Chain: post-DPI size assert → WPF recomputes Left/Top → LocationChanged arms the save timer → transient committed. Plus bottom-snapped docks clamped with the OLD height (37px hang-off), and a clamped position could be committed as the new home. Fixes: DPI size assert runs inside the `_applyingPosition` guard + discards the pending save; `ApplyStoredPosition` re-runs after the assert (only when the window sits on its home monitor — parked docks stay parked, cross-monitor re-homes keep their pending sync); display changes now DISCARD pending saves instead of flushing them; and `_displaced` extended to "stored spot doesn't fit at this scale (got clamped)" — saves suppressed while displaced, user drag re-homes.
- **Process lesson (cost ~3 confused runs): a `Select-Object -Last 2` on build output swallowed a compile error and I "verified" a stale binary.** Scripts now check `$LASTEXITCODE` and throw on build failure — do the same.
- Full drill passes: 100%→150%→edit on/off→100% leaves every dock byte-exact at baseline; bottom-snapped docks sit flush at both scales; errors.log clean. Stacher dock config restored after the corruption (left=1517).

### 2026-06-12 — T1.8 user-pass fixes: mid-drag DPI proportions + white icon corners
- **User report 1 (125%→100% drag loses proportions):** the native move loop re-proposes the drag-start pixel size in every WM_MOVING, so after a mid-drag DPI crossing it re-stretched the window each mouse move while the content rescaled (my robotic test used MoveWindow, no move loop — missed it). WM_MOVING now re-derives size as `DIP × current DpiScale` and runs even with snapping off (it used to early-out, leaving the stale size uncorrected).
- **User report 2 (white icon corners):** two causes. (a) Real pipeline bug: `IShellItemImageFactory` returns **straight-alpha** DIBs — robotically proven by edge pixels with color channels > alpha (impossible premultiplied) — while we declared them Pbgra32; AA corner pixels rendered too bright. `ShellIcons.CopyPixels` now premultiplies (verified: 0 violations after fix). (b) Source-data: Steam's `Aragami 2.url` IconFile is a single 32px fully OPAQUE frame (corner = #E7F9FB, α=255) — white corners are baked in; Explorer shows the same. Not fixable app-side; custom icon override (FR-9 slot, UI later) is the user's workaround.
- User to verify: drag a dock 125%↔100% mid-drag (proportions should stay), and rounded icons (Stacher) should lose the white corner dots. Aragami's corners will remain — source data.

### 2026-06-12 — T1.8 per-monitor DPI (code complete)
- PMv2 manifest (+ `dpiAware` system-aware fallback). `Monitors` interop now reports each display's effective DPI (`GetDpiForMonitor`, MDT_EFFECTIVE_DPI — verified on learn.microsoft.com). `MonitorLayout` reworked: pixel rects for all cross-monitor geometry, per-monitor DIP sizes for within-monitor math (mixed-DPI DIP rects are NOT one coordinate space). `DockWindow` now positions in raw pixels via new `Docky.Interop.WindowGeometry` (GetWindowRect/MoveWindow) — placement moved from ctor to `OnSourceInitialized` (needs the HWND; still pre-first-paint). Config schema unchanged: Left/Top are DIPs in the home monitor's own scale.
- **Big find: WPF never resizes layered (`AllowsTransparency`) windows on WM_DPICHANGED.** The visual tree rescales but the old pixel size sticks — content clips, and WPF re-derives DIP size from the stale pixels (`ActualWidth` drifted 120→80). Windows' suggested rect is useless too (it suggests the unchanged size). Fix: `OnDpiChanged` asserts pixel size = DIP size × new scale (deferred past WPF's own handling), refetches shell icons at the new physical size, and recomputes percentage widths.
- **Verified robotically** (DISPLAYCONFIG scale tool flips DISPLAY2 100↔150% live; all probes on a PMv2 thread — system-aware probes get virtualized coordinates): dock on DISPLAY2 at 150% = exactly (work+450, work+300) 180×111 px for a 120×74 DIP dock; restore = exact original rect; cross-monitor MoveWindow 150%↔100% resizes 180↔120 px and re-homes config; live "50% of screen" on the scaled monitor = 960 px = 640 DIP × 1.5, and stays 960 px (= 960 DIP) after restoring 100% — DIP semantics consistent across scales. errors.log clean. User's dock untouched throughout.
- Tooling for future agents: `%TEMP%\DpiTool.cs` (set per-monitor scale via DISPLAYCONFIG -3/-4), `MonProbe.cs` (per-monitor work areas + DPI, has `GoPerMonitor()` for the probe thread), `DockLister.cs`, `DpiProbe.cs` (window awareness/DPI).
- User to verify (AC: crispness): set DISPLAY2 to 125/150%, drag a dock across monitors — icons should re-render crisp (not blurry-upscaled) and the dock should keep proportions; also eyeball the empty-hint/dialog text at the scaled size.

### 2026-06-12 — T1.7 closed (user pass + duplicate-offset fix)
- User confirmed the full T1.7 lifecycle works. One report: **duplicating an edge-snapped dock hid the copy behind the original** — the +24/+24 offset got clamped back onto the source by ApplyStoredPosition. Fix: the clone now offsets 100 DIPs toward its monitor's vertical center (top-half docks go down, bottom-half go up; headless fallback keeps +24). Verified robotically on the real bottom-snapped dock: copy landed exactly 100 above / 24 right; deleted the test copy via the confirm-dialog path afterwards (also re-exercised delete→trash). T1.7 → done.
- Next: T1.8 (per-monitor DPI pass). Carry-over from yesterday's log: the persisted edit-mode recentering quirk (±21px on kill mid-edit) is worth folding into T1.8/T4.2.

### 2026-06-11 — T1.7 multiple docks (code complete)
- T1.7 in 4 slices, all committed: (1) `ConfigStore.DeleteDock` archives to `docks/trash/` (collision-safe, never overwrites an earlier archive) + `DockManager` owning all windows — App now loads every dock file; (2) tray "New dock" spawns near cursor via the legacy `Monitor=null` adoption path + flips global edit mode on so the new dock inherits it; "Drag an app here" hint visible whenever a dock has 0 items; (3) background menu Rename…/Duplicate/Delete dock… — `Dialogs/PromptWindow` is a themed unowned modal activated explicitly (a NOACTIVATE owner pushes MessageBox behind everything, T1.3 finding); `ConfigStore.DuplicateDock` clones via serializer round-trip (fresh ids) so future style fields can't be missed; (4) other docks feed `SnapSolver` as snap targets via `DockManager.OtherDockRects`.
- **Guard added:** `DockWindow.Closed` stops the pending position-save timer — without it a debounced save could resurrect a deleted dock's json after `DeleteDock`.
- **Verified robotically** (SendInput + UIAutomation): Duplicate → 3rd window at exactly +24/+24 with "… copy" name; Rename via PromptWindow → json name "Tools"; Delete via confirm → window gone, json in trash; restart → deleted stays deleted, survivors restore; tray right-click → "New dock" → window near tray cursor (clamped into work area), monitor adopted, main dock grew 274→316 = "+" button = edit mode propagated. errors.log clean throughout.
- **UIA gotcha for future agents:** dock context menus self-dismiss well under 1s under synthetic input — `FindFirst` immediately after the click (the menu is queryable at 0ms), not after a polite sleep; menus left open swallow the next click as a dismiss.
- **Cleanup note:** killing the app while edit mode is on persists the edit-mode recentering (dock shifted 21px = half the "+" button width). Restored the user's dock by hand. Pre-existing quirk, not T1.7-specific — worth a look in T1.8/T4.2.
- User to verify: empty-dock hint visuals, dialog look & feel, New dock spawning in edit mode, dragging a dock snapping to another dock's edges.

### 2026-06-11 — tray menu root cause found + T1.6 closed
- **Tray menu first-open flash, FINAL fix (user confirmed):** the chain had three layers — (1) H.NotifyIcon's custom tooltip popup killing the menu ~1s in (fixed: `UseStandardTooltip`), (2) H.NotifyIcon's own ShowContextMenu activating the *message window* after open on the menu's first-ever open (fixed: menu no longer assigned to `TaskbarIcon.ContextMenu`; we open it ourselves on `TrayRightMouseUp`), and (3) the real kicker: **`SetForegroundWindow` fails on hidden windows**, so pre-activating the invisible tray message window did nothing. The working pattern: foreground a *visible* window of ours (the dock) BEFORE opening — same owner pattern the dock menus use. `ActivateWindow` also gained an `AttachThreadInput` fallback (verified on learn.microsoft.com) for when another process holds the foreground lock.
- Side effect (user liked it): opening the tray menu surfaces the dock. Per follow-up request, **enabling edit mode now raises docks too** (SetEditMode activates the window).
- Menu label "Alignment" → **"Icon alignment"** (user: ambiguous with dock alignment).
- T1.6 user pass: sizes, alignment, auto-fit greying all confirmed → T1.6 done.

### 2026-06-11 — T1.6 sizing modes and alignment
- T1.6 code complete. `DockConfig`: `SizeMode` (autoFit/percentage/fixed) + `SizePercent` + `FixedWidth` + `Alignment`. `RowLayout.Solve` in Core = pure main-axis math (alignment offsets + whole-item overflow), 9 unit tests; `AlignedRowPanel` consumes it. **All hit math (SlotOrigin/ReorderTargetIndex/InsertionIndexFromX) now runs through the same solver** — left-packed assumptions would break under center/end/spread.
- Overflow decision resolved + SPEC updated: clip whole items, "»" chip overlaid at the row's right edge, tooltip = hidden count.
- UI: dock context menu gains Size (Auto-fit / 25·33·50·75·100% / Fixed) and Alignment (Left/Center/Right/Spread, disabled in auto-fit) submenus; entering Fixed seeds FixedWidth with the current width. Edge-drag: 8px invisible grips (SizeWE cursor) on left/right edges, visible only in edit mode + Fixed; left grip anchors the right edge.
- **Verified robotically:** 50% → exactly 1280px on the 2560 monitor; fixed 700 → 700px, survives restart; 100% spans 2560, re-spans to 1920 on a live resolution change and back, errors.log clean. **Caught & fixed:** the display-change handler's RecomputeSize armed the position-save timer outside the programmatic guard, so a transient resolution change permanently rewrote the stored position (1318→958); now the timer is discarded after programmatic relayout — retested, config survives the cycle.
- User to verify: Size/Alignment menus, edge-drag resize feel, alignment visuals, "»" indicator when shrinking below content width.

### 2026-06-11 — T1.3 closed + removal/paste UX (user feedback)
- T1.3 verification completed by user: exe/folder/document/browser-URL drops land at the drop index with correct types and icons; URL + file-path pastes work. Restart persistence and edge-case unit tests (UNC, .lnk, query-string URL) verified robotically. T1.3 → done.
- **Removal confirmation dropped** (user call): the MessageBox opened BEHIND other windows (NOACTIVATE owner can't foreground its dialogs) and re-adding an item is one drag anyway. Drag-off + context-menu Remove are now instant.
- **Paste position fixed:** "Paste item" inserted at the end instead of the right-click index — now uses the same insertion index as "Add divider".
- All Phase 1 tasks through T1.5 now done; next: T1.6 (sizing modes), then T1.7, T1.8, CP-B.

### 2026-06-11 — T1.5 follow-up fixes (user feedback)
- **Snapping didn't engage at all (user):** `DragMove()` runs a *native modal move loop* — the WPF window never holds mouse capture and fighting the loop's SetWindowPos from LocationChanged is wrong anyway. Rewrote as a `WM_MOVING` WndProc hook (verified on learn.microsoft.com: 0x0216, RECT in screen px, return TRUE): adjust the proposed rect in-message. Marshalling lives in `Docky.Interop.WindowMessages`; snap math unchanged (SnapSolver, now fed pixels with a DPI-scaled threshold).
- **Tray context menu flashes closed on first right-click (user):** same focus-arbitration disease as the dock menus — fixed identically by foregrounding the owner *before* the menu opens, via `TrayRightMouseDown` + `TrayIcon.WindowHandle` (H.NotifyIcon exposes the tray's message window).
- **Show Desktop hides docks (user):** Win+D raises the desktop over all normal windows (it does NOT minimize — the OnStateChanged guard can't see it). Deferred to T2.6 desktop-pinned layering per plan; recorded as priority in Notes.
- User to verify: tray right-click opens on first try; edit-mode drag snaps to edges/center and respects the toggle.
- **Tray menu round 2 (user: now ALWAYS closes after 1s):** pre-activating the message window made it worse. Real culprit: H.NotifyIcon's *custom tooltip* is a WPF popup that Windows requests ~1s into a hover (NIN_POPUPOPEN) — it steals capture and dismisses the menu; once per hover session, which explained "first click dies, second survives". Fix: `TrayIcon.UseStandardTooltip = true` (shell-drawn tooltip, no popup) + removed the pre-activation. **User confirmed working.**
- **Snap too sticky (user: slow drags can't unsnap, fast ones can):** the move loop bases each WM_MOVING proposal on the previous (snapped) rect, so any per-message delta below the threshold re-snaps forever. Fix: capture cursor→window offset at WM_ENTERSIZEMOVE (`NativeCursor.GetCursorPos`, verified on learn.microsoft.com) and snap the *cursor-implied* rect instead — symmetric snap/unsnap threshold.

### 2026-06-11 — T1.5 positioning, multi-monitor, snapping
- T1.5 code complete + verified. `Docky.Interop.Monitors` (EnumDisplayMonitors/GetMonitorInfoW, verified on learn.microsoft.com; `[UnmanagedCallersOnly]` callback + GCHandle for results). `DockConfig.Monitor` (device name; null = legacy absolute → adopted on first load, no schema bump needed since the field defaults). `AppConfig.SnapToEdges` (default on, tray menu toggle). `SnapSolver` in Core = pure snap geometry (work-area edges + horizontal center + other-dock abut/align), 7 unit tests.
- Displacement model: home monitor missing → park on primary but **suppress config sync** so the stored home survives; restore on `SystemEvents.DisplaySettingsChanged`; an explicit user DragMove clears displacement and re-homes. Programmatic moves re-home via the existing 500ms debounce.
- Snap only engages during a background DragMove, detected as `IsMouseCaptured && Mouse.LeftButton == Pressed` (item drags capture the element, not the window).
- **Verified robotically on real 2-monitor setup** (DISPLAY1 2560×1440 primary, DISPLAY2 1920×1080): legacy config adoption ✓; MoveWindow to DISPLAY2 re-homes config (left=420 relative) ✓; restart returns to (-1500,900) on DISPLAY2 ✓; `DisplaySwitch /internal` parks dock at primary (420,900) with home config intact ✓; `/extend` restores to DISPLAY2 live ✓; errors.log clean throughout. Dock restored to user's original spot afterwards.
- User to verify: drag dock near a screen edge in edit mode (should snap flush within ~12px), then tray → "Snap to edges" off and confirm it stops.
- Gotcha for future agents: `$pid` is read-only in PowerShell; robotic window scripts live at `%TEMP%\DockFinder.cs` (re-`Add-Type -Path` each call).
- Next: T1.6 (sizing modes + overflow decision).

### 2026-06-11 — post-T1.4 UX fixes: tray edit indicator, app icon, accent
- **Tray icon root cause (two crashes' worth):** H.NotifyIcon 2.3.2's `IconSource` only converts URI-backed images — `RenderTargetBitmap` throws `NotImplementedException`, memory-stream `BitmapFrame` throws `UriFormatException` (silently, post-handler). Fix: set `TaskbarIcon.Icon` (`System.Drawing.Icon`, transitively available via H.GeneratedIcons.System.Drawing) — bypasses the conversion entirely. Edit icon = app icon + accent badge, wrapped in an in-memory single-PNG-entry ICO (verified `System.Drawing.Icon` parses PNG entries fine on net8).
- **New app icon:** user-supplied metal "D" artwork → `assets/docky-source.webp` + `assets/make-icon.ps1` (regenerable). WebP had alpha flattened onto black; script crops to the measured plate (bbox 8,0 1240×1240, corner radius 246px, identical on all 4 corners) and clips each size analytically → 9 PNG-entry sizes 16–256.
- **Accent confirmed working:** `DwmGetColorizationColor` returns 0xE3AD0000 (#AD0000 dark red) at runtime; App.Resources override beats merged Theme.xaml. User's "no red accent" complaint was the tray icon never swapping, not the brush.
- PowerShell gotcha for future scripts: `New-Object Type($a, (New-Object ...))` mangles nested ctor args — use `[Type]::new()`.
- User to verify: tray icon shows the D artwork; clicking it toggles edit mode and a red-badged icon appears; edit outline is dark red.
- **Follow-up crash (user: exit-edit-mode killed the app):** `TaskbarIcon.Icon` setter DISPOSES the previously assigned icon (`OnIconChanged` → old value disposed), so swapping back to a cached master threw `ObjectDisposedException`. Worse: tray events run in a raw window-message callback, so the exception skipped `DispatcherUnhandledException` and killed the process with an empty errors.log (Event Log only). Fixes: hand the setter throwaway `Clone()`s and keep masters; added `AppDomain.UnhandledException` logger (log-only — can't swallow those).
- Edit indicator redesigned per user: accent **glow outline** around the icon (DropShadowEffect + 1.5px rim, corner ratio matching the artwork) instead of the easy-to-miss dot badge.
- **Glow v2 (user: border visible but "not glowing, still pretty dark"):** two causes — DropShadowEffect at 32px washes out when the shell downscales to tray size, and the user's accent #AD0000 is itself dark. Now renders at native `GetSystemMetrics(SM_CXSMICON)` size (new `Docky.Interop.SystemMetrics`; API verified on learn.microsoft.com), accent pushed to full brightness (`Brighten`: scale max channel to 255 → #FF0000), manual 3-layer stroke glow + 30% wash over the plate. Normal icon also created at native size (crisper). Prototyped in PowerShell at 16/24px before porting.

### 2026-06-11 — T1.4 edit mode, reorder, dividers
- T1.4 code complete + committed. Divider = DockItemType.Divider (narrow 14px slot, themed line, no tooltip/launch, menu = Remove only). Edit mode: dashed accent outline + "+" button (OpenFileDialog multiselect), drag-to-reorder with live collection Move (the moving gap IS the insertion indicator — interpreted plan's "insertion indicator" this way), drag-off >24px dims item + confirm-remove on release, background drag still moves dock. Per-dock "Locked" toggle in background menu overrides global edit mode (DockConfig.Locked). Layout math now variable-width (SlotIndexFromX/InsertionIndexFromX walk cumulative slot widths).
- Item context menus suppressed in edit mode (background menu still available); item left-click launches only when NOT in edit mode.
- Verified robotically: Add divider via background menu lands at right-click index, width math exact (332 = 312+20), divider survives restart. **Menu popups flip upward near screen bottom** — locate popup rect before blind-clicking (technique: enumerate Docky-pid visible windows ≠ "Dock" title).
- User to verify (needs tray Edit mode): reorder drag, drag-off remove confirm, "+" picker, Locked behavior.
- Next: T1.5 (positioning/multi-monitor/snapping) and T1.6 (sizing modes) — both depend only on T1.4.

### 2026-06-11 — T1.3 drag-and-drop + paste
- T1.3 code complete + committed: DockItemFactory.FromString in Core/Items (URL scheme check guards against drive paths parsing as file:// URIs; www. → https; quoted paths unwrapped; .lnk always App — shell launch handles folder-target lnks). IFileSystemProbe injected; 15 unit tests. Dock: AllowDrop + FileDrop/UnicodeText extraction, positional insertion (DropIndexFromPoint rounds to nearest slot boundary), background context menu "Paste item".
- **Ctrl+V decision:** literal Ctrl+V can't reach a WS_EX_NOACTIVATE window (no keyboard focus); plan's "or via context menu" path implemented instead. Recorded as Decision below.
- **Fix:** favicon fetches now send User-Agent "Docky/0.1" — wikipedia.org 403s UA-less requests (found when pasted wikipedia item fell back to glyph).
- Verified robotically: full paste flow (clipboard URL → background menu → Paste item → json has 5th item, url type, favicon cached on restart). Synthetic right-clicks DO work now — the earlier "menus don't open synthetically" mystery was the insta-close bug; corrected in this log.
- User to verify: real drags (exe from Explorer, folder, browser URL drag), drop-position insertion.
- Next: T1.4 edit mode/reorder/dividers.

### 2026-06-11 — T1.2 all item types + context menu
- T1.2 code complete + committed: FaviconCache (direct https://host/favicon.ico fetch, raw bytes cached per-host in %APPDATA%\Docky\icons, BitmapDecoder best-frame pick, null→themed globe glyph via TargetNullValue); ShellOperations.ShowProperties in Interop (ShellExecuteEx + SEE_MASK_INVOKEIDLIST — Process.Start can't do verbs needing idlists); launcher verbs (runas elevation, explorer /select reveal); per-item context menu built in code (admin entry apps-only, file-location/properties hidden for URLs); middle-click = plain Open; Remove with confirm + live collection update.
- **Bug found & fixed:** item tooltips defaulted to Placement=Mouse and intercepted clicks when hovering before clicking (WindowFromPoint hit the tooltip popup). Now ToolTipService.Placement=Top, offset -8 — tooltips sit above the dock, out of the click path.
- Border AA feedback from user → UseLayoutRounding=True on DockWindow; revisit properly in T2.1/T2.2 styling.
- Verified live: github favicon fetched+cached (6.5KB), file item opened .txt (notepad), folder item opened Explorer (+1 window), URL item fired browser. 13/13 tests.
- User to confirm: favicon visible on dock, context menu entries per type, middle-click, "Open as administrator" UAC.
- Next: T1.3 drag-and-drop + paste (type inference in Core — unit-test it).

### 2026-06-11 — T1.1 items render and launch
- T1.1 code complete + committed: DockItem/DockItemType in Core (string enums in JSON for hand-editing), ShellIcons in Interop (IShellItemImageFactory → GetDIBits → premultiplied BGRA byte[]; WPF-free so the boundary holds), IconCache in App (Task.Run + frozen BitmapSource, Pbgra32), item DataTemplate with hover highlight + tooltip, launch via Process.Start(UseShellExecute) — wraps ShellExecuteEx, handles runas verb later.
- Dock auto-fits content in code (no SizeToContent — avoids the WPF AllowsTransparency+SizeToContent quirks); constants documented in DockWindow.
- Verified: 13/13 tests (3 new interop smoke tests: notepad icon, folder icon, missing→null); 10-item dock rect exactly 602×74 as computed; SendInput click on item 1 launched notepad without the dock taking focus.
- Test data: current %APPDATA% dock has 10 hand-written system apps (Access.lnk among them) for verification. User confirms icon visuals/hover/no-hitch.
- Next: T1.2 (all item types + context menu), then T1.3 drag-drop. T1.4 can run parallel after T1.1.

### 2026-06-11 — T0.4 config store + CP-A (Phase 0 complete)
- T0.4 done: Docky.Core/Configuration (DockConfig, AppConfig, ConfigStore, ConfigMigrations). Atomic writes (tmp+File.Move overwrite), corrupt→.bak+defaults, migration dispatch with injectable steps (no real migrations yet, current=1). 9 unit tests.
- DockWindow persists position on LocationChanged (500ms debounce) — covers any move source, not just DragMove. Tray "Edit mode" item now toggles temporary move mode (drag dock background; replaced properly in T1.4).
- App loads first dock file only until T1.7 (extra files preserved, not shown).
- Verified live: fresh profile creates bottom-center dock json; external MoveWindow → json updates; restart restores (200,300); truncated json → .bak + new default dock, no crash; CP-A fresh-profile cycle 1/1/1/1.
- Note: corruption test wiped the dock's position config (by design); current %APPDATA% dock is a fresh default.
- Next: T1.1 (items render and launch — first end-to-end launch slice).

### 2026-06-11 — T0.3 dock window shell
- T0.3 code complete: DockWindow (borderless, transparent, themed via Theming/Theme.xaml), WS_EX_TOOLWINDOW + WS_EX_NOACTIVATE applied via new Docky.Interop.WindowStyling (LibraryImport; AllowUnsafeBlocks enabled on Interop project only — required by SYSLIB1062). Tray Pause wired to dock visibility.
- **Added beyond plan scope (justified):** OnStateChanged guard restoring WindowState.Normal — discovered that programmatic minimize (Win+M, "minimize all" tools, and the CC screenshot sandbox) parks borderless docks as a 160×28 sliver. Docks now refuse to minimize.
- Verified programmatically: rect bottom-center (1020,1292)-(1540,1376) on 2560×1440 primary, ToolWindow+NoActivate flags set, SW_MINIMIZE bounces (stays Normal, rect unchanged), SendInput click on dock leaves foreground window unchanged (no focus steal).
- **Sandbox note for future agents:** computer-use screenshots HIDE (minimize) non-allowlisted windows — the dock will never appear in agent screenshots and used to get stuck minimized before the guard. Don't chase that ghost; verify visuals via the user.
- Pending user confirmation: dock visible & styled over wallpaper; Pause/unpause via tray menu.

### 2026-06-11 — T0.2 tray-only shell
- T0.2 code complete: TrayIconHost (H.NotifyIcon.Wpf), single-instance mutex, ShutdownMode=OnExplicitShutdown, MainWindow removed, placeholder assets/docky.ico (dark bar + 3 teal dots), menu stubs disabled until their tasks land.
- **Dependency gotcha:** H.NotifyIcon.Wpf 2.4.x dropped net8.0 (ships net462/net10.0 only) → NU1701 with warnings-as-errors. Pinned **2.3.2** (last net8.0-windows version). Future agents: do not bump this package while we target net8.0.
- Verified: no taskbar button / no main window (MainWindowHandle=0), single instance (2nd launch exits), tray icon present with "Docky" tooltip (visual, via screenshot), context menu opens. Exit-menu click pending user confirmation (computer-use can't click inside the unsigned dev app's own menu).
- Next: T0.3 (dock window shell; also wire tray "Pause").

### 2026-06-11 — T0.1 solution scaffold
- T0.1 done: sln + 5 projects, references wired, Directory.Build.props (nullable, warnings-as-errors, C# 12), git initialized, all ACs verified (clean build 0 warnings, 2 placeholder tests pass, Core has zero UI/interop refs).
- Machine note: .NET SDK 10.0.301 installed; .NET 8 (8.0.28) runtime present, so net8.0 target per SPEC works. `dotnet new sln` on SDK 10 emits `.slnx` by default — recreated with `--format sln` to match the documented `Docky.sln`. Future agents: don't "upgrade" to slnx.
- Template `Class1.cs` files deleted from Core/Interop; xunit template tests kept as the placeholder tests.
- Next: T0.2 (tray-only shell, H.NotifyIcon.Wpf — pre-approved dependency).

### 2026-06-11 — planning session
- Created SPEC.md v0.2 (PRD reviewed with user: sizing modes + opt-in magnification added).
- Created plan.md + this tracker. No code exists yet; next task is T0.1.
