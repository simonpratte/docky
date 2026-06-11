using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using Docky.Core.Configuration;

namespace Docky.App.Docks;

/// <summary>
/// Opens dock items with their Windows default behavior (FR-11). UseShellExecute routes
/// through ShellExecuteEx, which handles exe, lnk, files, folders, and URLs uniformly.
/// </summary>
public static class DockItemLauncher
{
    public static void Launch(DockItem item)
    {
        try
        {
            Process.Start(new ProcessStartInfo { FileName = item.Target, UseShellExecute = true });
        }
        catch (Exception ex) when (ex is Win32Exception or FileNotFoundException or InvalidOperationException)
        {
            // Missing or blocked targets fail silently for now; user-visible feedback arrives with T1.2's context menu.
        }
    }
}
