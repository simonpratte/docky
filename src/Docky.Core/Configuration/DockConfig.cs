namespace Docky.Core.Configuration;

/// <summary>Persisted state of a single dock (one file under docks/). FR-32.</summary>
public sealed class DockConfig
{
    public int SchemaVersion { get; set; } = ConfigMigrations.CurrentVersion;
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "Dock";

    /// <summary>
    /// Device name of the monitor this dock lives on (e.g. <c>\\.\DISPLAY1</c>).
    /// When set, Left/Top are DIP offsets from that monitor's work-area origin; when
    /// null (legacy configs), they are absolute virtual-screen DIPs and the app adopts
    /// a monitor on first load (FR-3).
    /// </summary>
    public string? Monitor { get; set; }

    public double Left { get; set; }
    public double Top { get; set; }

    // Moves into the full per-dock style model in T2.1 (FR-20).
    public double IconSize { get; set; } = 36;

    /// <summary>A locked dock ignores global edit mode (launch-only).</summary>
    public bool Locked { get; set; }

    public List<DockItem> Items { get; set; } = [];
}
