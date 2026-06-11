using System.Windows;
using System.Windows.Interop;
using Docky.Interop;

namespace Docky.App.Docks;

public partial class DockWindow : Window
{
    public DockWindow()
    {
        InitializeComponent();

        // Hardcoded bottom-center position until the config store lands (T0.4).
        var workArea = SystemParameters.WorkArea;
        Left = workArea.Left + (workArea.Width - Width) / 2;
        Top = workArea.Bottom - Height - 16;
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
