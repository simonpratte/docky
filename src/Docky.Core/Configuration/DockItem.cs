namespace Docky.Core.Configuration;

public enum DockItemType
{
    App,
    File,
    Folder,
    Url,

    /// <summary>Visual separator; participates in ordering like any item (FR-8).</summary>
    Divider,
}

/// <summary>One launchable entry in a dock (FR-7).</summary>
public sealed class DockItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DockItemType Type { get; set; } = DockItemType.App;

    /// <summary>What gets launched: an exe/lnk path, file/folder path, or URL.</summary>
    public string Target { get; set; } = "";

    /// <summary>Tooltip/label text; empty means "derive from the target" (FR-10).</summary>
    public string DisplayName { get; set; } = "";

    /// <summary>Optional user-chosen icon file overriding shell extraction (FR-9).</summary>
    public string? CustomIconPath { get; set; }
}
