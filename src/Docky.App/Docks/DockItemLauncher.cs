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
    public static void Launch(DockItem item) => Start(item.Target, verb: null);

    /// <summary>Apps only: launch elevated via the runas verb (UAC prompt).</summary>
    public static void LaunchElevated(DockItem item) => Start(item.Target, verb: "runas");

    /// <summary>Opens an Explorer window with the item's target selected.</summary>
    public static void RevealInExplorer(DockItem item) =>
        Start("explorer.exe", verb: null, arguments: $"/select,\"{item.Target}\"");

    private static void Start(string fileName, string? verb, string? arguments = null)
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments ?? "",
                Verb = verb ?? "",
                UseShellExecute = true,
            });
        }
        catch (Exception ex) when (ex is Win32Exception or FileNotFoundException or InvalidOperationException)
        {
            // Includes a declined UAC prompt (ERROR_CANCELLED). Missing-target feedback is M2 polish.
        }
    }
}
