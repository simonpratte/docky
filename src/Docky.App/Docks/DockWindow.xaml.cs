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
using Docky.Interop;

namespace Docky.App.Docks;

public partial class DockWindow : Window
{
    // Layout constants; must stay in sync with DockWindow.xaml until per-dock styling lands (T2.1).
    private const double ChromePadding = 10;
    private const double ItemPadding = 8;
    private const double ItemMargin = 3;
    private const double BorderPx = 2;
    private const double EmptyDockWidth = 160;

    private readonly DockConfig _config;
    private readonly Action<DockConfig> _save;
    private readonly DispatcherTimer _positionSaveTimer;
    private readonly ObservableCollection<DockItemViewModel> _items;
    private bool _moveMode;

    public DockWindow(DockConfig config, Action<DockConfig> save)
    {
        InitializeComponent();
        _config = config;
        _save = save;
        Left = config.Left;
        Top = config.Top;

        _items = new ObservableCollection<DockItemViewModel>(
            config.Items.Select(item => new DockItemViewModel(item, config.IconSize)));
        ItemsHost.ItemsSource = _items;
        RecomputeSize();
        Loaded += OnLoadedLoadIcons;

        // Persist position no matter how the window was moved, debounced to one write per move.
        _positionSaveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        _positionSaveTimer.Tick += (_, _) =>
        {
            _positionSaveTimer.Stop();
            _config.Left = Left;
            _config.Top = Top;
            _save(_config);
        };
        LocationChanged += (_, _) =>
        {
            _positionSaveTimer.Stop();
            _positionSaveTimer.Start();
        };
    }

    /// <summary>Temporary move mode until real edit mode lands (T1.4): drag anywhere on the dock to reposition.</summary>
    public void SetMoveMode(bool enabled)
    {
        _moveMode = enabled;
        Cursor = enabled ? Cursors.SizeAll : null;
    }

    private void RecomputeSize()
    {
        var slot = _config.IconSize + ItemPadding * 2;
        var step = slot + ItemMargin * 2;
        Width = _items.Count == 0
            ? EmptyDockWidth
            : BorderPx + ChromePadding * 2 + _items.Count * step;
        Height = BorderPx + ChromePadding * 2 + slot;
    }

    private async void OnLoadedLoadIcons(object sender, RoutedEventArgs e) => await LoadIconsAsync(_items.ToList());

    private async Task LoadIconsAsync(IReadOnlyList<DockItemViewModel> items)
    {
        var dpiScale = VisualTreeHelper.GetDpi(this).DpiScaleX;
        foreach (var item in items)
        {
            item.Icon = await IconCache.GetAsync(item.Model, (int)Math.Ceiling(item.IconSize * dpiScale));
        }
    }

    private void OnDockDragOver(object sender, DragEventArgs e)
    {
        e.Effects = HasDroppableData(e.Data) ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private void OnDockDrop(object sender, DragEventArgs e)
    {
        InsertFromStrings(ExtractStrings(e.Data), DropIndexFromPoint(e.GetPosition(this)));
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

    /// <summary>Maps a drop point to an insertion index between item slots.</summary>
    private int DropIndexFromPoint(Point windowPoint)
    {
        var step = _config.IconSize + ItemPadding * 2 + ItemMargin * 2;
        var contentLeft = BorderPx / 2 + ChromePadding;
        var index = (int)Math.Round((windowPoint.X - contentLeft) / step);
        return Math.Clamp(index, 0, _items.Count);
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

    private void PasteFromClipboard()
    {
        IReadOnlyList<string> raws =
            Clipboard.ContainsFileDropList()
                ? Clipboard.GetFileDropList().Cast<string>().ToList()
                : Clipboard.ContainsText() ? [Clipboard.GetText().Trim()] : [];
        InsertFromStrings(raws, _items.Count);
    }

    protected override void OnMouseRightButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseRightButtonUp(e);
        if (e.Handled || _moveMode)
        {
            return;
        }

        WindowStyling.ActivateWindow(new WindowInteropHelper(this).Handle);
        var menu = new ContextMenu();
        var paste = new MenuItem
        {
            Header = "Paste item",
            IsEnabled = Clipboard.ContainsText() || Clipboard.ContainsFileDropList(),
        };
        paste.Click += (_, _) => PasteFromClipboard();
        menu.Items.Add(paste);
        menu.PlacementTarget = this;
        menu.IsOpen = true;
    }

    private void OnItemClicked(object sender, MouseButtonEventArgs e)
    {
        if (!_moveMode && sender is FrameworkElement { DataContext: DockItemViewModel vm })
        {
            DockItemLauncher.Launch(vm.Model);
        }
    }

    private void OnItemMouseUp(object sender, MouseButtonEventArgs e)
    {
        // Middle-click = plain Open (FR-11/FR-13: stays "new instance" once running apps land).
        if (e.ChangedButton == MouseButton.Middle && !_moveMode
            && sender is FrameworkElement { DataContext: DockItemViewModel vm })
        {
            DockItemLauncher.Launch(vm.Model);
        }
    }

    private void OnItemRightClicked(object sender, MouseButtonEventArgs e)
    {
        if (_moveMode || sender is not FrameworkElement { DataContext: DockItemViewModel vm } element)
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
        var answer = MessageBox.Show(
            $"Remove \"{vm.DisplayName}\" from this dock?", "Docky",
            MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (answer != MessageBoxResult.Yes)
        {
            return;
        }

        _config.Items.Remove(vm.Model);
        _items.Remove(vm);
        _save(_config);
        RecomputeSize();
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        if (_moveMode)
        {
            DragMove();
        }
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        WindowStyling.MakeUnfocusableToolWindow(new WindowInteropHelper(this).Handle);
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
