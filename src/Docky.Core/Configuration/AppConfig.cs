namespace Docky.Core.Configuration;

/// <summary>Persisted app-wide settings (config.json). General options arrive in later tasks.</summary>
public sealed class AppConfig
{
    public int SchemaVersion { get; set; } = ConfigMigrations.CurrentVersion;

    /// <summary>Snap docks to work-area edges and other docks while dragging (FR-2).</summary>
    public bool SnapToEdges { get; set; } = true;
}
