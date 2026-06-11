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

    // Main-axis sizing (FR-4). Cross axis is always content-derived.
    public DockSizeMode SizeMode { get; set; } = DockSizeMode.AutoFit;

    /// <summary>Main-axis length as a percentage of the home monitor's work area (Percentage mode).</summary>
    public double SizePercent { get; set; } = 50;

    /// <summary>Main-axis length in DIPs (Fixed mode).</summary>
    public double FixedWidth { get; set; } = 480;

    /// <summary>Item alignment when the dock is longer than its content (FR-4).</summary>
    public Layout.RowAlignment Alignment { get; set; } = Layout.RowAlignment.Center;

    /// <summary>A locked dock ignores global edit mode (launch-only).</summary>
    public bool Locked { get; set; }

    public List<DockItem> Items { get; set; } = [];
}
