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
    private const double SnapThreshold = 12;

    private readonly DockConfig _config;
    private readonly Action<DockConfig> _save;
    private readonly Func<bool> _snapEnabled;
    private readonly DispatcherTimer _positionSaveTimer;
    private readonly ObservableCollection<DockItemViewModel> _items;

    private bool _globalEditMode;
    private bool _editMode;
    private bool _displaced;        // home monitor absent; parked on primary until it returns
    private bool _applyingPosition; // programmatic placement in progress
    private (double X, double Y)? _moveGrabOffset; // cursor minus window origin (px) during a move loop

    private DockItemViewModel? _dragItem;
    private FrameworkElement? _dragElement;
    private Point _dragStart;
    private Point _grabOffset;
    private bool _dragging;
    private bool _removePending;

    public DockWindow(DockConfig config, Action<DockConfig> save, Func<bool> snapEnabled)
    {
        InitializeComponent();
        _config = config;
        _save = save;
        _snapEnabled = snapEnabled;

        _items = new ObservableCollection<DockItemViewModel>(
            config.Items.Select(item => new DockItemViewModel(item, config.IconSize)));
        ItemsHost.ItemsSource = _items;
        RecomputeSize();
        ApplyStoredPosition();
        Loaded += OnLoadedLoadIcons;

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
        Closed += (_, _) => SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
    }

    // ---- Positioning: monitor-relative storage, snapping, display changes (FR-2, FR-3) ----

    private double DpiScale => VisualTreeHelper.GetDpi(this).DpiScaleX;

    /// <summary>Places the window from config: on its home monitor if present, else primary.</summary>
    private void ApplyStoredPosition()
    {
        var monitors = MonitorLayout.GetAll(DpiScale);
        _applyingPosition = true;
        try
        {
            if (monitors.Count == 0)
            {
                // Headless transition (RDP, sleep): keep raw values, fixed on next display change.
                Left = _config.Left;
                Top = _config.Top;
                return;
            }

            if (_config.Monitor is null)
            {
                // Legacy absolute position (pre-T1.5): adopt whichever monitor it is on.
                var adopted = MonitorLayout.Containing(
                    monitors, new Point(_config.Left + Width / 2, _config.Top + Height / 2));
                _config.Monitor = adopted.Device;
                _config.Left -= adopted.WorkArea.X;
                _config.Top -= adopted.WorkArea.Y;
                _save(_config);
            }

            var home = MonitorLayout.ByDevice(monitors, _config.Monitor);
            _displaced = home is null;
            var area = (home ?? MonitorLayout.Primary(monitors)).WorkArea;
            Left = Clamp(area.X + _config.Left, area.X, area.Right - Width);
            Top = Clamp(area.Y + _config.Top, area.Y, area.Bottom - Height);
        }
        finally
        {
            _applyingPosition = false;
        }
    }

    /// <summary>Re-homes the config to wherever the window sits now.</summary>
    private void SyncConfigPosition()
    {
        var monitors = MonitorLayout.GetAll(DpiScale);
        if (monitors.Count == 0)
        {
            return;
        }

        var monitor = MonitorLayout.Containing(monitors, new Point(Left + Width / 2, Top + Height / 2));
        _config.Monitor = monitor.Device;
        _config.Left = Left - monitor.WorkArea.X;
        _config.Top = Top - monitor.WorkArea.Y;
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
                _moveGrabOffset = (cursorX - Left * DpiScale, cursorY - Top * DpiScale);
                return 0;
            }
            case WindowMessages.WmExitSizeMove:
                _moveGrabOffset = null;
                return 0;
            case WindowMessages.WmMoving when _snapEnabled():
                break;
            default:
                return 0;
        }

        var (left, top, right, bottom) = WindowMessages.ReadRect(lParam);
        double candidateLeft = left, candidateTop = top;
        if (_moveGrabOffset is { } grab)
        {
            var (cursorX, cursorY) = NativeCursor.GetPosition();
            candidateLeft = cursorX - grab.X;
            candidateTop = cursorY - grab.Y;
        }

        var center = new Point(candidateLeft + (right - left) / 2.0, candidateTop + (bottom - top) / 2.0);
        var monitors = Monitors.GetAll();
        if (monitors.Count == 0)
        {
            return 0;
        }
        var monitor = monitors.FirstOrDefault(m =>
            center.X >= m.Bounds.Left && center.X < m.Bounds.Right
            && center.Y >= m.Bounds.Top && center.Y < m.Bounds.Bottom) ?? monitors[0];

        var work = monitor.WorkArea;
        var (snappedLeft, snappedTop) = SnapSolver.Snap(
            new RectD(candidateLeft, candidateTop, right - left, bottom - top),
            new RectD(work.Left, work.Top, work.Width, work.Height),
            [], // other docks become snap targets in T1.7
            SnapThreshold * DpiScale);

        WindowMessages.WriteRect(
            lParam,
            (int)Math.Round(snappedLeft),
            (int)Math.Round(snappedTop),
            (int)Math.Round(snappedLeft) + (right - left),
            (int)Math.Round(snappedTop) + (bottom - top));
        handled = true;
        return 1; // TRUE: message processed
    }

    private void OnDisplaySettingsChanged(object? sender, EventArgs e) =>
        Dispatcher.BeginInvoke(() =>
        {
            // Flush any pending user move first so it isn't lost, then re-resolve the home
            // monitor: restores docks when their monitor returns, parks them when it left.
            if (_positionSaveTimer.IsEnabled)
            {
                _positionSaveTimer.Stop();
                if (!_displaced)
                {
                    SyncConfigPosition();
                    _save(_config);
                }
            }
            ApplyStoredPosition();
        });

    private static double Clamp(double value, double min, double max) =>
        Math.Max(min, Math.Min(value, Math.Max(min, max)));

    public void SetEditMode(bool globalEditMode)
    {
        _globalEditMode = globalEditMode;
        ApplyEditMode();
    }

    private void ApplyEditMode()
    {
        _editMode = _globalEditMode && !_config.Locked;
        EditOutline.Visibility = _editMode ? Visibility.Visible : Visibility.Collapsed;
        AddButton.Visibility = _editMode ? Visibility.Visible : Visibility.Collapsed;
        Chrome.Cursor = _editMode ? Cursors.SizeAll : null;
        RecomputeSize();
    }

    private void RecomputeSize()
    {
        var contentWidth = _items.Sum(vm => vm.SlotWidth + ItemMargin * 2)
                           + (_editMode ? AddButtonWidth + ItemMargin * 2 : 0);
        var slotHeight = _config.IconSize + ItemPadding * 2;
        AddButton.Height = slotHeight;

        var newWidth = contentWidth == 0 ? EmptyDockWidth : BorderPx + ChromePadding * 2 + contentWidth;
        if (IsLoaded && !double.IsNaN(Width) && Math.Abs(newWidth - Width) > 0.1)
        {
            // Grow/shrink symmetrically: keep the dock's center where the user put it.
            Left += (Width - newWidth) / 2;
        }
        Width = newWidth;
        Height = BorderPx + ChromePadding * 2 + slotHeight;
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

    /// <summary>Top-left of the slot at the given index, in window coordinates.</summary>
    private Point SlotOrigin(int index)
    {
        var x = BorderPx / 2 + ChromePadding + ItemMargin;
        for (var i = 0; i < index; i++)
        {
            x += _items[i].SlotWidth + ItemMargin * 2;
        }
        return new Point(x, BorderPx / 2 + ChromePadding);
    }

    /// <summary>
    /// Reorder target for a dragged item: its insertion position among the OTHER items.
    /// Excluding the dragged item keeps slot boundaries stable during the drag — computing
    /// against the live layout makes unequal-width swaps (divider vs icon) flicker.
    /// </summary>
    private int ReorderTargetIndex(DockItemViewModel dragged, double x)
    {
        var cumulative = BorderPx / 2 + ChromePadding;
        var index = 0;
        foreach (var vm in _items)
        {
            if (vm == dragged)
            {
                continue;
            }
            var outer = vm.SlotWidth + ItemMargin * 2;
            if (x < cumulative + outer / 2)
            {
                break;
            }
            cumulative += outer;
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
                    RemoveItem(vm); // has its own confirmation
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

    private void RemoveItem(DockItemViewModel vm)
    {
        var prompt = vm.IsDivider ? "Remove this divider?" : $"Remove \"{vm.DisplayName}\" from this dock?";
        var answer = MessageBox.Show(prompt, "Docky", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (answer != MessageBoxResult.Yes)
        {
            return;
        }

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

    private void PasteFromClipboard()
    {
        IReadOnlyList<string> raws =
            Clipboard.ContainsFileDropList()
                ? Clipboard.GetFileDropList().Cast<string>().ToList()
                : Clipboard.ContainsText() ? [Clipboard.GetText().Trim()] : [];
        InsertFromStrings(raws, _items.Count);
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
        paste.Click += (_, _) => PasteFromClipboard();
        menu.Items.Add(paste);

        menu.Items.Add(new Separator());
        var locked = new MenuItem { Header = "Locked", IsCheckable = true, IsChecked = _config.Locked };
        locked.Click += (_, _) =>
        {
            _config.Locked = locked.IsChecked;
            _save(_config);
            ApplyEditMode();
        };
        menu.Items.Add(locked);

        menu.PlacementTarget = this;
        menu.IsOpen = true;
    }

    // ---- Layout math (variable slot widths: dividers are narrower than icons) ----

    /// <summary>Boundary index (0.._items.Count) nearest to an X coordinate, for insertions.</summary>
    private int InsertionIndexFromX(double x)
    {
        var cumulative = BorderPx / 2 + ChromePadding;
        for (var i = 0; i < _items.Count; i++)
        {
            var outer = _items[i].SlotWidth + ItemMargin * 2;
            if (x < cumulative + outer / 2)
            {
                return i;
            }
            cumulative += outer;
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
