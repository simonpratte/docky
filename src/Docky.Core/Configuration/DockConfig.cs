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
}
