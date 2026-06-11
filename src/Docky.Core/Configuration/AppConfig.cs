namespace Docky.Core.Configuration;

/// <summary>Persisted app-wide settings (config.json). General options arrive in later tasks.</summary>
public sealed class AppConfig
{
    public int SchemaVersion { get; set; } = ConfigMigrations.CurrentVersion;
}
