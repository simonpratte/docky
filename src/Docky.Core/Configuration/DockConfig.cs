namespace Docky.Core.Configuration;

/// <summary>Persisted state of a single dock (one file under docks/). FR-32.</summary>
public sealed class DockConfig
{
    public int SchemaVersion { get; set; } = ConfigMigrations.CurrentVersion;
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "Dock";

    // Window position in DIPs. Monitor-relative storage lands with multi-monitor support (T1.5).
    public double Left { get; set; }
    public double Top { get; set; }

    // Moves into the full per-dock style model in T2.1 (FR-20).
    public double IconSize { get; set; } = 36;

    /// <summary>A locked dock ignores global edit mode (launch-only).</summary>
    public bool Locked { get; set; }

    public List<DockItem> Items { get; set; } = [];
}
