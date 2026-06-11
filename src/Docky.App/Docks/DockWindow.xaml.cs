using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using Docky.Core.Configuration;
using Docky.Interop;

namespace Docky.App.Docks;

public partial class DockWindow : Window
{
    private readonly DockConfig _config;
    private readonly Action<DockConfig> _save;
    private readonly DispatcherTimer _positionSaveTimer;
    private bool _moveMode;

    public DockWindow(DockConfig config, Action<DockConfig> save)
    {
        InitializeComponent();
        _config = config;
        _save = save;
        Left = config.Left;
        Top = config.Top;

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
