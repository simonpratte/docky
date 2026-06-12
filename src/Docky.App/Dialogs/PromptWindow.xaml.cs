using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using Docky.Interop;

namespace Docky.App.Dialogs;

/// <summary>
/// Minimal themed modal for confirmations and one-line text input. Exists because the
/// docks are WS_EX_NOACTIVATE: a MessageBox owned by one opens BEHIND other windows
/// (T1.3 finding), so dialogs are unowned and explicitly activated instead.
/// </summary>
public partial class PromptWindow : Window
{
    private PromptWindow(string message, string? detail, string? inputInitial, string okLabel)
    {
        InitializeComponent();
        MessageText.Text = message;
        OkButton.Content = okLabel;
        if (detail is not null)
        {
            DetailText.Text = detail;
            DetailText.Visibility = Visibility.Visible;
        }
        if (inputInitial is not null)
        {
            InputBox.Text = inputInitial;
            InputBox.Visibility = Visibility.Visible;
        }

        Loaded += (_, _) =>
        {
            WindowStyling.ActivateWindow(new WindowInteropHelper(this).Handle);
            if (InputBox.IsVisible)
            {
                InputBox.Focus();
                InputBox.SelectAll();
            }
        };
    }

    public static bool Confirm(string message, string? detail = null, string okLabel = "OK") =>
        new PromptWindow(message, detail, inputInitial: null, okLabel).ShowDialog() == true;

    /// <summary>Returns the entered text, or null when cancelled.</summary>
    public static string? Input(string message, string initial, string okLabel = "OK")
    {
        var window = new PromptWindow(message, detail: null, initial, okLabel);
        return window.ShowDialog() == true ? window.InputBox.Text : null;
    }

    private void OnOk(object sender, RoutedEventArgs e) => DialogResult = true;

    private void OnDragArea(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is not System.Windows.Controls.TextBox)
        {
            DragMove();
        }
    }
}
