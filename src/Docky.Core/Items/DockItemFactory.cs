using Docky.Core.Configuration;

namespace Docky.Core.Items;

/// <summary>Filesystem checks behind an interface so type inference is unit-testable (UNC paths etc.).</summary>
public interface IFileSystemProbe
{
    bool FileExists(string path);
    bool DirectoryExists(string path);
}

public sealed class FileSystemProbe : IFileSystemProbe
{
    public static FileSystemProbe Instance { get; } = new();
    public bool FileExists(string path) => File.Exists(path);
    public bool DirectoryExists(string path) => Directory.Exists(path);
}

/// <summary>Infers the item type for dropped/pasted strings (FR-6).</summary>
public static class DockItemFactory
{
    /// <summary>Returns a typed item, or null when the string is neither a URL nor an existing path.</summary>
    public static DockItem? FromString(string raw, IFileSystemProbe fs)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        var text = raw.Trim().Trim('"');
        if (text.StartsWith("www.", StringComparison.OrdinalIgnoreCase))
        {
            text = "https://" + text;
        }

        // Scheme check is required: bare drive paths parse as absolute "file://" URIs.
        if (Uri.TryCreate(text, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https")
        {
            return new DockItem { Type = DockItemType.Url, Target = text };
        }

        if (fs.DirectoryExists(text))
        {
            return new DockItem { Type = DockItemType.Folder, Target = text };
        }

        if (fs.FileExists(text))
        {
            var extension = Path.GetExtension(text);
            var isLaunchable = extension.Equals(".exe", StringComparison.OrdinalIgnoreCase)
                            || extension.Equals(".lnk", StringComparison.OrdinalIgnoreCase);
            return new DockItem { Type = isLaunchable ? DockItemType.App : DockItemType.File, Target = text };
        }

        return null;
    }
}
