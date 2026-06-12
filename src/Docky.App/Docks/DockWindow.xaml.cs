using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Docky.App.Icons;
using Docky.Core.Configuration;
using Docky.Core.Items;
using Docky.Core.Layout;
using Docky.Interop;
using Microsoft.Win32;

namespace Docky.App.Docks;

public partial class DockWindow : Window
{
    // Layout constants; must stay in sync with DockWindow.xaml until per-dock styling lands (T2.1).
    private const double ChromePadding = 10;
    private const double ItemPadding = 8;
    private const double ItemMargin = 3;
    private const double BorderPx = 2;
    private const double EmptyDockWidth = 160;
    private const double AddButtonWidth = 36;
    private const double DragStartThreshold = 4;
    private const double RemoveDistance = 24;
    private const double SnapThreshold = 30;
    private const double MinDockWidth = 120;

    private readonly DockConfig _config;
    private readonly DockManager _manager;
    private readonly Action<DockConfig> _save;
    private readonly Func<bool> _snapEnabled;
    private readonly DispatcherTimer _positionSaveTimer;
    private readonly ObservableCollection<DockItemViewModel> _items;

    private bool _globalEditMode;
    private bool _editMode;
    private bool _displaced;        // home monitor absent; parked on primary until it returns
    private bool _applyingPosition; // programmatic placement in progress
    private (double X, double Y)? _moveGrabOffset; // cursor minus window origin (px) during a move loop
    private AlignedRowPanel? _itemsPanel;
    private (double CursorPxX, double LeftPx, double WidthDip, bool LeftSide)? _gripDrag;

    private DockItemViewModel? _dragItem;
    private FrameworkElement? _dragElement;
    private Point _dragStart;
    private Point _grabOffset;
    private bool _dragging;
    private bool _removePending;

    public DockWindow(DockConfig config, DockManager manager)
    {
        InitializeComponent();
        _config = config;
        _manager = manager;
        _save = manager.SaveDock;
        _snapEnabled = () => manager.SnapEnabled;

        _items = new ObservableCollection<DockItemViewModel>(
            config.Items.Select(item => new DockItemViewModel(item, config.IconSize)));
        ItemsHost.ItemsSource = _items;
        RecomputeSize();
        // Position is applied in OnSourceInitialized: cross-monitor placement happens in
        // pixels (FR-5), which needs the HWND. That runs inside Show(), before first paint.
        Loaded += OnLoadedLoadIcons;
        Loaded += (_, _) => HookItemsPanel();

        // Persist position no matter how the window was moved, debounced to one write per move.
        _positionSaveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        _positionSaveTimer.Tick += (_, _) =>
        {
            _positionSaveTimer.Stop();
            if (_displaced)
            {
                return; // exiled to the primary: keep the stored home for the replug restore
            }
            SyncConfigPosition();
            _save(_config);
        };
        LocationChanged += (_, _) =>
        {
            if (_applyingPosition)
            {
                return;
            }
            _positionSaveTimer.Stop();
            _positionSaveTimer.Start();
        };

        SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
        Closed += (_, _) =>
        {
            // A pending position save must not resurrect a deleted dock's file.
            _positionSaveTimer.Stop();
            SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
        };
    }

    // ---- Positioning: monitor-relative storage, snapping, display changes (FR-2, FR-3) ----

    private double DpiScale => VisualTreeHelper.GetDpi(this).DpiScaleX;

    private nint Hwnd => new WindowInteropHelper(this).Handle;

    /// <summary>Window rect in screen pixels; null until the HWND exists.</summary>
    internal RectD? PxBounds =>
        Hwnd is var hwnd && hwnd != 0 && WindowGeometry.GetBounds(hwnd) is { } px
            ? new RectD(px.Left, px.Top, px.Width, px.Height)
            : null;

    /// <summary>
    /// Places the window from config: on its home monitor if present, else primary.
    /// All cross-monitor math is in pixels — config offsets are DIPs in the HOME
    /// monitor's scale, converted with that monitor's own DPI (FR-5).
    /// </summary>
    private void ApplyStoredPosition()
    {
        var hwnd = Hwnd;
        if (hwnd == 0 || WindowGeometry.GetBounds(hwnd) is not { } px)
        {
            return; // pre-HWND; OnSourceInitialized calls again
        }

        var monitors = MonitorLayout.GetAll();
        if (monitors.Count == 0)
        {
            return; // headless transition (RDP, sleep): leave it, fixed on next display change
        }

        _applyingPosition = true;
        try
        {
            if (_config.Monitor is null)
            {
                // Legacy absolute DIPs (pre-T1.5, written under one uniform scale — this
                // window's startup scale): adopt whichever monitor that point lands on.
                var scale = DpiScale;
                var adopted = MonitorLayout.ContainingPx(
                    monitors, _config.Left * scale + px.Width / 2.0, _config.Top * scale + px.Height / 2.0);
                _config.Monitor = adopted.Device;
                _config.Left = (_config.Left * scale - adopted.PxWorkArea.Left) / adopted.Scale;
                _config.Top = (_config.Top * scale - adopted.PxWorkArea.Top) / adopted.Scale;
                _save(_config);
            }

            var home = MonitorLayout.ByDevice(monitors, _config.Monitor);
            var target = home ?? MonitorLayout.Primary(monitors);
            var work = target.PxWorkArea;
            var rawX = work.Left + _config.Left * target.Scale;
            var rawY = work.Top + _config.Top * target.Scale;
            var x = Clamp(rawX, work.Left, work.Right - px.Width);
            var y = Clamp(rawY, work.Top, work.Bottom - px.Height);
            // Displaced = not where the config says (home monitor gone, or the stored
            // spot doesn't fit at the current scale and got clamped). While displaced,
            // position saves are suppressed so the parked spot never overwrites the
            // stored home; an explicit user drag re-homes and clears the flag.
            _displaced = home is null || Math.Abs(x - rawX) > 1 || Math.Abs(y - rawY) > 1;
            WindowGeometry.SetPosition(hwnd, (int)Math.Round(x), (int)Math.Round(y));
        }
        finally
        {
            _applyingPosition = false;
        }
    }

    /// <summary>Re-homes the config to wherever the window sits now (pixel-space read).</summary>
    private void SyncConfigPosition()
    {
        var hwnd = Hwnd;
        if (hwnd == 0 || WindowGeometry.GetBounds(hwnd) is not { } px)
        {
            return;
        }

        var monitors = MonitorLayout.GetAll();
        if (monitors.Count == 0)
        {
            return;
        }

        var monitor = MonitorLayout.ContainingPx(monitors, px.Left + px.Width / 2.0, px.Top + px.Height / 2.0);
        _config.Monitor = monitor.Device;
        _config.Left = (px.Left - monitor.PxWorkArea.Left) / monitor.Scale;
        _config.Top = (px.Top - monitor.PxWorkArea.Top) / monitor.Scale;
    }

    /// <summary>
    /// Snaps the proposed rect of a WM_MOVING message. DragMove runs a native modal move
    /// loop (the WPF window never holds mouse capture), so adjusting the rect in-message
    /// is the only approach that doesn't fight the loop's own SetWindowPos calls.
    /// All math is in screen pixels, the message's coordinate space.
    /// </summary>
    private nint OnWindowMessage(nint hwnd, int msg, nint wParam, nint lParam, ref bool handled)
    {
        switch (msg)
        {
            // Anchor the drag to the cursor: the move loop bases each proposal on the
            // PREVIOUS (snapped) position, so snapping the proposal directly makes the
            // window inescapably sticky under slow mouse movement. Snapping the rect the
            // cursor actually implies keeps the threshold symmetric for snap and unsnap.
            case WindowMessages.WmEnterSizeMove:
            {
                var (cursorX, cursorY) = NativeCursor.GetPosition();
                if (WindowGeometry.GetBounds(hwnd) is { } px)
                {
                    _moveGrabOffset = (cursorX - px.Left, cursorY - px.Top);
                }
                return 0;
            }
            case WindowMessages.WmMoving:
                break;
            default:
                return 0;
        }

        var (left, top, right, bottom) = WindowMessages.ReadRect(lParam);
        // The move loop re-proposes the pixel size captured at drag start; after a
        // mid-drag DPI crossing that stale size re-stretches the window on every mouse
        // move (content rescales, window doesn't). Re-derive the pixel size from the
        // DIP size at the window's CURRENT dpi instead of trusting the proposal.
        var width = (int)Math.Round(Width * DpiScale);
        var height = (int)Math.Round(Height * DpiScale);
        double candidateLeft = left, candidateTop = top;
        if (_moveGrabOffset is { } grab)
        {
            var (cursorX, cursorY) = NativeCursor.GetPosition();
            candidateLeft = cursorX - grab.X;
            candidateTop = cursorY - grab.Y;
        }

        var snappedLeft = candidateLeft;
        var snappedTop = candidateTop;
        var monitors = Monitors.GetAll();
        if (_snapEnabled() && monitors.Count > 0)
        {
            var center = new Point(candidateLeft + width / 2.0, candidateTop + height / 2.0);
            var monitor = monitors.FirstOrDefault(m =>
                center.X >= m.Bounds.Left && center.X < m.Bounds.Right
                && center.Y >= m.Bounds.Top && center.Y < m.Bounds.Bottom) ?? monitors[0];

            var work = monitor.WorkArea;
            (snappedLeft, snappedTop) = SnapSolver.Snap(
                new RectD(candidateLeft, candidateTop, width, height),
                new RectD(work.Left, work.Top, work.Width, work.Height),
                _manager.OtherDockRects(this),
                SnapThreshold * DpiScale);
        }

        WindowMessages.WriteRect(
            lParam,
            (int)Math.Round(snappedLeft),
            (int)Math.Round(snappedTop),
            (int)Math.Round(snappedLeft) + width,
            (int)Math.Round(snappedTop) + height);
        handled = true;
        return 1; // TRUE: message processed
    }

    private void OnDisplaySettingsChanged(object? sender, EventArgs e) =>
        Dispatcher.BeginInvoke(() =>
        {
            // Discard (don't flush) any pending position save: around a display change
            // it is almost always a transient from the change itself (OS/DPI-driven
            // moves), and committing it corrupts the stored home. Real user moves
            // already saved on drag release.
            _positionSaveTimer.Stop();
            RecomputeSize(); // percentage docks re-span their monitor's new resolution
            ApplyStoredPosition();
            // RecomputeSize's recentering ran outside the _applyingPosition guard and armed
            // the save timer; discard it so a transient clamp never rewrites the stored home.
            _positionSaveTimer.Stop();
        });

    private static double Clamp(double value, double min, double max) =>
        Math.Max(min, Math.Min(value, Math.Max(min, max)));

    public void SetEditMode(bool globalEditMode)
    {
        _globalEditMode = globalEditMode;
        if (globalEditMode)
        {
            // Edit mode means the user wants to work on the dock: surface it above
            // whatever currently covers it (user request, 2026-06-11).
            WindowStyling.ActivateWindow(new WindowInteropHelper(this).Handle);
        }
        ApplyEditMode();
    }

    private void ApplyEditMode()
    {
        _editMode = _globalEditMode && !_config.Locked;
        EditOutline.Visibility = _editMode ? Visibility.Visible : Visibility.Collapsed;
        AddButton.Visibility = _editMode ? Visibility.Visible : Visibility.Collapsed;
        Chrome.Cursor = _editMode ? Cursors.SizeAll : null;
        UpdateGripVisibility();
        RecomputeSize();
    }

    private void RecomputeSize()
    {
        var slotHeight = _config.IconSize + ItemPadding * 2;
        AddButton.Height = slotHeight;

        // Empty docks teach (SPEC §5): show the hint and keep room for it even when
        // edit mode adds the "+" button to an otherwise empty dock.
        EmptyHint.Visibility = _items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        var contentWidth = _items.Sum(vm => vm.SlotWidth + ItemMargin * 2)
                           + (_editMode ? AddButtonWidth + ItemMargin * 2 : 0);
        var newWidth = _config.SizeMode switch
        {
            DockSizeMode.Percentage => HomeWorkAreaWidth() * _config.SizePercent / 100,
            DockSizeMode.Fixed => _config.FixedWidth,
            _ when _items.Count == 0 => Math.Max(EmptyDockWidth, BorderPx + ChromePadding * 2 + contentWidth),
            _ => BorderPx + ChromePadding * 2 + contentWidth,
        };
        newWidth = Math.Max(MinDockWidth, newWidth);

        if (IsLoaded && !double.IsNaN(Width) && Math.Abs(newWidth - Width) > 0.1)
        {
            ShiftForResize(Width, newWidth);
        }
        Width = newWidth;
        Height = BorderPx + ChromePadding * 2 + slotHeight;
    }

    /// <summary>
    /// Repositions for a width change: an edge lying flush against a neighbor dock or
    /// the work-area edge stays anchored (so snapped-together docks don't drift apart);
    /// otherwise the dock keeps its center. Pixel-space — WPF's Left setter maps DIPs
    /// to pixels unreliably for layered windows on scaled monitors.
    /// </summary>
    private void ShiftForResize(double oldWidthDip, double newWidthDip)
    {
        const double flushTolerancePx = 2;
        var hwnd = Hwnd;
        if (hwnd == 0 || WindowGeometry.GetBounds(hwnd) is not { } px)
        {
            return;
        }

        var deltaPx = (oldWidthDip - newWidthDip) * DpiScale; // positive when shrinking
        var shift = deltaPx / 2;
        var monitors = Monitors.GetAll();
        if (monitors.Count > 0)
        {
            var centerX = px.Left + px.Width / 2.0;
            var centerY = px.Top + px.Height / 2.0;
            var work = (monitors.FirstOrDefault(m =>
                centerX >= m.Bounds.Left && centerX < m.Bounds.Right
                && centerY >= m.Bounds.Top && centerY < m.Bounds.Bottom) ?? monitors[0]).WorkArea;
            var neighbors = _manager.OtherDockRects(this);
            var leftFlush = Math.Abs(px.Left - work.Left) <= flushTolerancePx
                            || neighbors.Any(n => Math.Abs(px.Left - n.Right) <= flushTolerancePx);
            var rightFlush = Math.Abs(px.Left + px.Width - work.Right) <= flushTolerancePx
                             || neighbors.Any(n => Math.Abs(px.Left + px.Width - n.Left) <= flushTolerancePx);
            if (leftFlush && !rightFlush)
            {
                shift = 0;
            }
            else if (rightFlush && !leftFlush)
            {
                shift = deltaPx;
            }
        }

        if (Math.Abs(shift) >= 1)
        {
            WindowGeometry.SetPosition(hwnd, (int)Math.Round(px.Left + shift), px.Top);
        }
    }

    private double HomeWorkAreaWidth()
    {
        var monitors = MonitorLayout.GetAll();
        if (monitors.Count == 0)
        {
            return SystemParameters.WorkArea.Width;
        }
        var home = (_config.Monitor is { } device ? MonitorLayout.ByDevice(monitors, device) : null)
                   ?? MonitorLayout.Primary(monitors);
        return home.DipWorkAreaWidth;
    }

    private void HookItemsPanel()
    {
        if (_itemsPanel is not null)
        {
            return;
        }
        _itemsPanel = FindVisualChild<AlignedRowPanel>(ItemsHost);
        if (_itemsPanel is null)
        {
            return;
        }
        _itemsPanel.Alignment = _config.Alignment;
        // Defer to dodge re-entrant layout: the event fires mid-arrange.
        _itemsPanel.HiddenCountChanged += (_, _) => Dispatcher.BeginInvoke(UpdateOverflowIndicator);
        UpdateOverflowIndicator();
    }

    private void UpdateOverflowIndicator()
    {
        var hidden = _itemsPanel?.HiddenCount ?? 0;
        OverflowIndicator.Visibility = hidden > 0 ? Visibility.Visible : Visibility.Collapsed;
        OverflowIndicator.ToolTip = hidden > 0 ? $"{hidden} more item{(hidden == 1 ? "" : "s")}" : null;
    }

    private static T? FindVisualChild<T>(DependencyObject root) where T : class
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T match)
            {
                return match;
            }
            if (FindVisualChild<T>(child) is { } nested)
            {
                return nested;
            }
        }
        return null;
    }

    private async void OnLoadedLoadIcons(object sender, RoutedEventArgs e) => await LoadIconsAsync(_items.ToList());

    private async Task LoadIconsAsync(IReadOnlyList<DockItemViewModel> items)
    {
        var dpiScale = VisualTreeHelper.GetDpi(this).DpiScaleX;
        foreach (var item in items.Where(i => !i.IsDivider))
        {
            item.Icon = await IconCache.GetAsync(item.Model, (int)Math.Ceiling(item.IconSize * dpiScale));
        }
    }

    // ---- Item interaction: click to launch, drag to reorder (edit mode), drag off to remove ----

    private void OnItemMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (!_editMode || sender is not FrameworkElement { DataContext: DockItemViewModel vm } element)
        {
            return;
        }

        _dragItem = vm;
        _dragElement = element;
        _dragStart = e.GetPosition(this);
        var origin = SlotOrigin(_items.IndexOf(vm));
        _grabOffset = new Point(_dragStart.X - origin.X, _dragStart.Y - origin.Y);
        _dragging = false;
        _removePending = false;
        element.CaptureMouse();
        e.Handled = true; // keep the window-level DragMove from kicking in
    }

    private void OnItemMouseMove(object sender, MouseEventArgs e)
    {
        if (_dragItem is null || _dragElement is null || e.LeftButton != MouseButtonState.Pressed)
        {
            return;
        }

        var pos = e.GetPosition(this);
        if (!_dragging)
        {
            if (Math.Abs(pos.X - _dragStart.X) < DragStartThreshold
                && Math.Abs(pos.Y - _dragStart.Y) < DragStartThreshold)
            {
                return;
            }

            // Drag begins: lift the element into a cursor-following ghost.
            _dragging = true;
            _dragElement.RenderTransform = new TranslateTransform();
            _dragElement.Opacity = 0.85;
            if (VisualTreeHelper.GetParent(_dragElement) is UIElement container)
            {
                Panel.SetZIndex(container, 100);
            }
        }

        var outside = pos.X < -RemoveDistance || pos.X > ActualWidth + RemoveDistance
                   || pos.Y < -RemoveDistance || pos.Y > ActualHeight + RemoveDistance;
        _removePending = outside;
        _dragElement.Opacity = outside ? 0.35 : 0.85;

        if (!outside)
        {
            var current = _items.IndexOf(_dragItem);
            var target = ReorderTargetIndex(_dragItem, pos.X);
            if (target != current)
            {
                _items.Move(current, target);
                var model = _config.Items[current];
                _config.Items.RemoveAt(current);
                _config.Items.Insert(target, model);
            }
        }

        // Glue the ghost to the cursor: offset from the slot the item currently occupies.
        var slot = SlotOrigin(_items.IndexOf(_dragItem));
        var transform = (TranslateTransform)_dragElement.RenderTransform;
        transform.X = pos.X - _grabOffset.X - slot.X;
        transform.Y = pos.Y - _grabOffset.Y - slot.Y;
    }

    // The panel places items via RowLayout.Solve; all hit math below must run through the
    // same solver with the same inputs, or alignment modes (center/end/spread) drift the
    // coordinates apart.

    private double RowOriginX => ItemsHost.TranslatePoint(new Point(), this).X;

    private RowPlacement PlaceRow(IReadOnlyList<double> widths) =>
        RowLayout.Solve(widths, _itemsPanel?.ActualWidth ?? double.PositiveInfinity, _config.Alignment);

    private double[] SlotWidths(Func<DockItemViewModel, bool>? exclude = null) =>
        _items.Where(vm => exclude is null || !exclude(vm))
            .Select(vm => vm.SlotWidth + ItemMargin * 2)
            .ToArray();

    /// <summary>Top-left of the slot at the given index, in window coordinates.</summary>
    private Point SlotOrigin(int index)
    {
        var widths = SlotWidths();
        var placement = PlaceRow(widths);
        var x = index < placement.VisibleCount ? placement.Offsets[index] : placement.ContentWidth;
        var origin = ItemsHost.TranslatePoint(new Point(), this);
        return new Point(origin.X + x + ItemMargin, origin.Y);
    }

    /// <summary>
    /// Reorder target for a dragged item: its insertion position among the OTHER items.
    /// Excluding the dragged item keeps slot boundaries stable during the drag — computing
    /// against the live layout makes unequal-width swaps (divider vs icon) flicker.
    /// </summary>
    private int ReorderTargetIndex(DockItemViewModel dragged, double x)
    {
        var others = SlotWidths(vm => vm == dragged);
        var placement = PlaceRow(others);
        var originX = RowOriginX;
        var index = 0;
        while (index < placement.VisibleCount
               && x >= originX + placement.Offsets[index] + others[index] / 2)
        {
            index++;
        }
        return index;
    }

    private void OnItemLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (_dragItem is not null)
        {
            var vm = _dragItem;
            var wasDragging = _dragging;
            var removePending = _removePending;
            _dragElement!.ReleaseMouseCapture();
            _dragElement.Opacity = 1.0;
            _dragElement.RenderTransform = null;
            if (VisualTreeHelper.GetParent(_dragElement) is UIElement container)
            {
                Panel.SetZIndex(container, 0);
            }
            _dragItem = null;
            _dragElement = null;
            _dragging = false;
            _removePending = false;

            if (wasDragging)
            {
                if (removePending)
                {
                    RemoveItem(vm);
                }
                else
                {
                    _save(_config);
                }
                e.Handled = true;
                return;
            }
        }

        if (!_editMode && !e.Handled
            && sender is FrameworkElement { DataContext: DockItemViewModel item } && !item.IsDivider)
        {
            DockItemLauncher.Launch(item.Model);
        }
    }

    private void OnItemMouseUp(object sender, MouseButtonEventArgs e)
    {
        // Middle-click = plain Open (FR-11/FR-13: stays "new instance" once running apps land).
        if (e.ChangedButton == MouseButton.Middle && !_editMode
            && sender is FrameworkElement { DataContext: DockItemViewModel vm } && !vm.IsDivider)
        {
            DockItemLauncher.Launch(vm.Model);
        }
    }

    private void OnItemRightClicked(object sender, MouseButtonEventArgs e)
    {
        if (_editMode || sender is not FrameworkElement { DataContext: DockItemViewModel vm } element)
        {
            return;
        }

        // Foreground the dock first (explicit SetForegroundWindow works despite WS_EX_NOACTIVATE);
        // without this the menu never dismisses on outside clicks, with activation-after-open it
        // insta-closes. Focus moving on right-click is normal menu behavior.
        WindowStyling.ActivateWindow(new WindowInteropHelper(this).Handle);

        var menu = BuildItemMenu(vm);
        menu.PlacementTarget = element;
        menu.IsOpen = true;
        e.Handled = true;
    }

    private ContextMenu BuildItemMenu(DockItemViewModel vm)
    {
        var menu = new ContextMenu();
        if (!vm.IsDivider)
        {
            AddMenuItem(menu, "Open", () => DockItemLauncher.Launch(vm.Model));
            if (vm.Model.Type == DockItemType.App)
            {
                AddMenuItem(menu, "Open as administrator", () => DockItemLauncher.LaunchElevated(vm.Model));
            }
            if (vm.Model.Type != DockItemType.Url)
            {
                AddMenuItem(menu, "Open file location", () => DockItemLauncher.RevealInExplorer(vm.Model));
                AddMenuItem(menu, "Properties", () => ShellOperations.ShowProperties(vm.Model.Target));
            }
            menu.Items.Add(new Separator());
        }
        AddMenuItem(menu, "Remove", () => RemoveItem(vm));
        return menu;
    }

    private static void AddMenuItem(ContextMenu menu, string header, Action action)
    {
        var item = new MenuItem { Header = header };
        item.Click += (_, _) => action();
        menu.Items.Add(item);
    }

    // No confirmation: a NOACTIVATE owner pushes MessageBox behind other windows, and
    // re-adding an item is one drag anyway (user call, 2026-06-11).
    private void RemoveItem(DockItemViewModel vm)
    {
        _config.Items.Remove(vm.Model);
        _items.Remove(vm);
        _save(_config);
        RecomputeSize();
    }

    // ---- Adding items: drops, paste, "+" picker, dividers ----

    private void OnDockDragOver(object sender, DragEventArgs e)
    {
        e.Effects = HasDroppableData(e.Data) ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private void OnDockDrop(object sender, DragEventArgs e)
    {
        InsertFromStrings(ExtractStrings(e.Data), InsertionIndexFromX(e.GetPosition(this).X));
        e.Handled = true;
    }

    private static bool HasDroppableData(IDataObject data) =>
        data.GetDataPresent(DataFormats.FileDrop) || data.GetDataPresent(DataFormats.UnicodeText);

    private static IReadOnlyList<string> ExtractStrings(IDataObject data)
    {
        if (data.GetDataPresent(DataFormats.FileDrop) && data.GetData(DataFormats.FileDrop) is string[] files)
        {
            return files;
        }
        if (data.GetDataPresent(DataFormats.UnicodeText) && data.GetData(DataFormats.UnicodeText) is string text
            && !string.IsNullOrWhiteSpace(text))
        {
            return [text.Trim()];
        }
        return [];
    }

    private async void InsertFromStrings(IReadOnlyList<string> raws, int index)
    {
        var added = new List<DockItemViewModel>();
        foreach (var raw in raws)
        {
            if (DockItemFactory.FromString(raw, FileSystemProbe.Instance) is not { } item)
            {
                continue;
            }

            var vm = new DockItemViewModel(item, _config.IconSize);
            _config.Items.Insert(index, item);
            _items.Insert(index, vm);
            added.Add(vm);
            index++;
        }

        if (added.Count == 0)
        {
            return;
        }

        _save(_config);
        RecomputeSize();
        await LoadIconsAsync(added);
    }

    private void InsertDivider(int index)
    {
        var divider = new DockItem { Type = DockItemType.Divider };
        _config.Items.Insert(index, divider);
        _items.Insert(index, new DockItemViewModel(divider, _config.IconSize));
        _save(_config);
        RecomputeSize();
    }

    private void PasteFromClipboard(int index)
    {
        IReadOnlyList<string> raws =
            Clipboard.ContainsFileDropList()
                ? Clipboard.GetFileDropList().Cast<string>().ToList()
                : Clipboard.ContainsText() ? [Clipboard.GetText().Trim()] : [];
        InsertFromStrings(raws, index);
    }

    private void OnAddMouseDown(object sender, MouseButtonEventArgs e) => e.Handled = true;

    private void OnAddClicked(object sender, MouseButtonEventArgs e)
    {
        WindowStyling.ActivateWindow(new WindowInteropHelper(this).Handle);
        var dialog = new OpenFileDialog
        {
            Title = "Add to dock",
            Multiselect = true,
            Filter = "All files|*.*",
        };
        if (dialog.ShowDialog() == true)
        {
            InsertFromStrings(dialog.FileNames, _items.Count);
        }
        e.Handled = true;
    }

    protected override void OnMouseRightButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseRightButtonUp(e);
        if (e.Handled)
        {
            return;
        }

        WindowStyling.ActivateWindow(new WindowInteropHelper(this).Handle);
        var insertIndex = InsertionIndexFromX(e.GetPosition(this).X);

        var menu = new ContextMenu();
        AddMenuItem(menu, "Add divider", () => InsertDivider(insertIndex));

        var paste = new MenuItem
        {
            Header = "Paste item",
            IsEnabled = Clipboard.ContainsText() || Clipboard.ContainsFileDropList(),
        };
        paste.Click += (_, _) => PasteFromClipboard(insertIndex);
        menu.Items.Add(paste);

        menu.Items.Add(new Separator());
        menu.Items.Add(BuildSizeMenu());
        menu.Items.Add(BuildAlignmentMenu());

        menu.Items.Add(new Separator());
        var locked = new MenuItem { Header = "Locked", IsCheckable = true, IsChecked = _config.Locked };
        locked.Click += (_, _) =>
        {
            _config.Locked = locked.IsChecked;
            _save(_config);
            ApplyEditMode();
        };
        menu.Items.Add(locked);

        menu.Items.Add(new Separator());
        AddMenuItem(menu, "Rename…", RenameDock);
        AddMenuItem(menu, "Duplicate", () => _manager.Duplicate(_config));
        AddMenuItem(menu, "Delete dock…", DeleteDock);

        menu.PlacementTarget = this;
        menu.IsOpen = true;
    }

    // ---- Dock lifecycle (FR-1) ----

    private void RenameDock()
    {
        if (Dialogs.PromptWindow.Input("Dock name", _config.Name, okLabel: "Rename") is { } name
            && !string.IsNullOrWhiteSpace(name))
        {
            _config.Name = name.Trim();
            _save(_config);
        }
    }

    private void DeleteDock()
    {
        if (Dialogs.PromptWindow.Confirm(
                $"Delete \"{_config.Name}\"?",
                "Its file is kept in the docks\\trash folder, so it can be restored by hand.",
                okLabel: "Delete"))
        {
            _manager.Delete(this, _config);
        }
    }

    // ---- Sizing modes and alignment (FR-4) ----

    private MenuItem BuildSizeMenu()
    {
        var size = new MenuItem { Header = "Size" };
        AddCheckedItem(size, "Auto-fit", _config.SizeMode == DockSizeMode.AutoFit,
            () => SetSizeMode(DockSizeMode.AutoFit));
        size.Items.Add(new Separator());
        foreach (var percent in new[] { 25, 33, 50, 75, 100 })
        {
            AddCheckedItem(size, $"{percent}% of screen",
                _config.SizeMode == DockSizeMode.Percentage && (int)_config.SizePercent == percent,
                () =>
                {
                    _config.SizePercent = percent;
                    SetSizeMode(DockSizeMode.Percentage);
                });
        }
        size.Items.Add(new Separator());
        AddCheckedItem(size, "Fixed — drag dock edges", _config.SizeMode == DockSizeMode.Fixed,
            () =>
            {
                _config.FixedWidth = Width; // start from the current size, then drag
                SetSizeMode(DockSizeMode.Fixed);
            });
        return size;
    }

    private MenuItem BuildAlignmentMenu()
    {
        var align = new MenuItem { Header = "Icon alignment", IsEnabled = _config.SizeMode != DockSizeMode.AutoFit };
        foreach (var (label, value) in new[]
                 {
                     ("Left", RowAlignment.Start),
                     ("Center", RowAlignment.Center),
                     ("Right", RowAlignment.End),
                     ("Spread", RowAlignment.SpaceBetween),
                 })
        {
            AddCheckedItem(align, label, _config.Alignment == value, () => SetAlignment(value));
        }
        return align;
    }

    private static void AddCheckedItem(MenuItem parent, string header, bool isChecked, Action action)
    {
        var item = new MenuItem { Header = header, IsChecked = isChecked };
        item.Click += (_, _) => action();
        parent.Items.Add(item);
    }

    private void SetSizeMode(DockSizeMode mode)
    {
        _config.SizeMode = mode;
        _save(_config);
        RecomputeSize();
        UpdateGripVisibility();
    }

    private void SetAlignment(RowAlignment alignment)
    {
        _config.Alignment = alignment;
        _save(_config);
        if (_itemsPanel is not null)
        {
            _itemsPanel.Alignment = alignment;
        }
    }

    private void UpdateGripVisibility()
    {
        var visible = _editMode && _config.SizeMode == DockSizeMode.Fixed;
        LeftGrip.Visibility = RightGrip.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
    }

    private void OnGripMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (PxBounds is not { } px)
        {
            return;
        }
        var (cursorX, _) = NativeCursor.GetPosition();
        _gripDrag = (cursorX, px.Left, Width, ReferenceEquals(sender, LeftGrip));
        ((UIElement)sender).CaptureMouse();
        e.Handled = true; // keep the window-level DragMove out of it
    }

    private void OnGripMouseMove(object sender, MouseEventArgs e)
    {
        if (_gripDrag is not { } drag || e.LeftButton != MouseButtonState.Pressed)
        {
            return;
        }

        var (cursorX, _) = NativeCursor.GetPosition();
        var scale = DpiScale;
        var deltaDip = (cursorX - drag.CursorPxX) / scale;
        var newWidth = Math.Max(MinDockWidth, drag.LeftSide ? drag.WidthDip - deltaDip : drag.WidthDip + deltaDip);
        if (drag.LeftSide && PxBounds is { } px)
        {
            // Anchor the right edge, in pixels (WPF's Left setter is unreliable here).
            var newLeftPx = drag.LeftPx + (drag.WidthDip - newWidth) * scale;
            WindowGeometry.SetPosition(Hwnd, (int)Math.Round(newLeftPx), (int)Math.Round(px.Top));
        }
        Width = newWidth;
    }

    private void OnGripMouseUp(object sender, MouseButtonEventArgs e)
    {
        if (_gripDrag is null)
        {
            return;
        }
        _gripDrag = null;
        ((UIElement)sender).ReleaseMouseCapture();
        _config.FixedWidth = Width;
        SyncConfigPosition();
        _save(_config);
        e.Handled = true;
    }

    // ---- Layout math (variable slot widths: dividers are narrower than icons) ----

    /// <summary>Boundary index (0.._items.Count) nearest to an X coordinate, for insertions.</summary>
    private int InsertionIndexFromX(double x)
    {
        var widths = SlotWidths();
        var placement = PlaceRow(widths);
        var originX = RowOriginX;
        for (var i = 0; i < placement.VisibleCount; i++)
        {
            if (x < originX + placement.Offsets[i] + widths[i] / 2)
            {
                return i;
            }
        }
        return _items.Count;
    }

    // ---- Window-level behavior ----

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        if (_editMode && !e.Handled)
        {
            DragMove(); // returns on release
            // The user explicitly placed the dock: it now lives here, even if it had been
            // parked away from a missing home monitor.
            _displaced = false;
            _positionSaveTimer.Stop();
            SyncConfigPosition();
            _save(_config);
        }
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var handle = new WindowInteropHelper(this).Handle;
        WindowStyling.MakeUnfocusableToolWindow(handle);
        HwndSource.FromHwnd(handle)?.AddHook(OnWindowMessage);
        ApplyStoredPosition();
    }

    // The window crossed to (or its monitor changed to) a different DPI. WPF rescales the
    // visuals; what it can't do is refetch shell icons at the new physical size (FR-5) or
    // recompute percentage widths against the new DIP work-area size.
    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
    {
        base.OnDpiChanged(oldDpi, newDpi);
        RecomputeSize();
        _ = LoadIconsAsync(_items.ToList());

        // WPF never resizes a layered (AllowsTransparency) window on a DPI change: the
        // old pixel size sticks (WM_DPICHANGED even "suggests" it), the rescaled content
        // clips, and WPF re-derives DIP size from those stale pixels. Assert the pixel
        // size the DIP size implies at the new scale, after WPF's own handling settles.
        var hwnd = Hwnd;
        Dispatcher.BeginInvoke(() =>
        {
            if (WindowGeometry.GetBounds(hwnd) is not { } px)
            {
                return;
            }

            _applyingPosition = true;
            try
            {
                WindowGeometry.SetBounds(hwnd, px.Left, px.Top,
                    (int)Math.Round(Width * newDpi.DpiScaleX),
                    (int)Math.Round(Height * newDpi.DpiScaleY));
            }
            finally
            {
                _applyingPosition = false;
            }
            // The resize makes WPF recompute Left/Top, arming the save timer with a
            // transient DPI-change position — committing that corrupts the stored home.
            _positionSaveTimer.Stop();

            // Same-monitor scale change: re-derive the (possibly clamped) position with
            // the NEW size — the display-change handler may have clamped using the old
            // height. Skipped while dragging (the move loop owns the position) and when
            // the window isn't on its home monitor (parked docks stay parked; a window
            // mid-re-home keeps its pending position sync).
            if (_moveGrabOffset is null && CurrentMonitorDevice() == _config.Monitor)
            {
                ApplyStoredPosition();
            }
        });
    }

    private string? CurrentMonitorDevice()
    {
        if (PxBounds is not { } px)
        {
            return null;
        }
        var monitors = MonitorLayout.GetAll();
        return monitors.Count == 0
            ? null
            : MonitorLayout.ContainingPx(monitors, px.Left + px.Width / 2, px.Top + px.Height / 2).Device;
    }

    // Docks are desktop fixtures: refuse minimize/maximize from Win+M, "minimize all" tools, etc.
    protected override void OnStateChanged(EventArgs e)
    {
        base.OnStateChanged(e);
        if (WindowState != WindowState.Normal)
        {
            WindowState = WindowState.Normal;
        }
    }
}
