using System.IO;

namespace Docky.App;

internal static class AppPaths
{
    public static string ConfigRoot { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Docky");

    public static string IconCacheDir { get; } = Path.Combine(ConfigRoot, "icons");
}
