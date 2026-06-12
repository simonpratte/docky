using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace Docky.Core.Configuration;

/// <summary>
/// JSON persistence under a root directory (%APPDATA%\Docky in production; a temp
/// directory in tests). Writes are atomic (temp + rename); unreadable files are
/// renamed to *.bak and replaced by defaults rather than crashing (FR-32).
/// </summary>
public sealed class ConfigStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    private readonly string _root;

    public ConfigStore(string rootDirectory)
    {
        _root = rootDirectory;
        Directory.CreateDirectory(DocksDirectory);
    }

    public string RootDirectory => _root;
    private string DocksDirectory => Path.Combine(_root, "docks");
    private string TrashDirectory => Path.Combine(DocksDirectory, "trash");
    private string AppConfigPath => Path.Combine(_root, "config.json");

    public AppConfig LoadAppConfig() => LoadFile<AppConfig>(AppConfigPath) ?? new AppConfig();

    public void SaveAppConfig(AppConfig config) => WriteAtomic(AppConfigPath, config);

    public IReadOnlyList<DockConfig> LoadDocks()
    {
        var docks = new List<DockConfig>();
        foreach (var file in Directory.EnumerateFiles(DocksDirectory, "*.json"))
        {
            if (LoadFile<DockConfig>(file) is { } dock)
            {
                docks.Add(dock);
            }
        }

        return docks;
    }

    public void SaveDock(DockConfig dock) =>
        WriteAtomic(Path.Combine(DocksDirectory, $"{dock.Id}.json"), dock);

    /// <summary>
    /// Deep-copies a dock with fresh identities (FR-1 duplicate). Round-trips through
    /// the serializer so properties added later are copied without touching this code.
    /// The caller adjusts name/position and saves.
    /// </summary>
    public DockConfig DuplicateDock(DockConfig source)
    {
        var clone = JsonSerializer.Deserialize<DockConfig>(
            JsonSerializer.Serialize(source, JsonOptions), JsonOptions)!;
        clone.Id = Guid.NewGuid();
        foreach (var item in clone.Items)
        {
            item.Id = Guid.NewGuid();
        }
        return clone;
    }

    /// <summary>
    /// Archives the dock's file to docks/trash/ instead of hard-deleting it
    /// (SPEC §13: never lose user docks). Never overwrites an earlier archive.
    /// </summary>
    public void DeleteDock(DockConfig dock)
    {
        var source = Path.Combine(DocksDirectory, $"{dock.Id}.json");
        if (!File.Exists(source))
        {
            return;
        }

        Directory.CreateDirectory(TrashDirectory);
        var target = Path.Combine(TrashDirectory, $"{dock.Id}.json");
        if (File.Exists(target))
        {
            target = Path.Combine(TrashDirectory, $"{dock.Id}.{DateTime.UtcNow:yyyyMMdd-HHmmss-fffffff}.json");
        }
        File.Move(source, target);
    }

    private static T? LoadFile<T>(string path) where T : class
    {
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            var root = JsonNode.Parse(File.ReadAllText(path)) as JsonObject
                       ?? throw new JsonException("Root is not a JSON object.");
            ConfigMigrations.MigrateToCurrent(root);
            return root.Deserialize<T>(JsonOptions);
        }
        catch (Exception ex) when (ex is JsonException or IOException or InvalidOperationException or FormatException)
        {
            BackUpCorrupt(path);
            return null;
        }
    }

    private static void BackUpCorrupt(string path)
    {
        try
        {
            File.Move(path, path + ".bak", overwrite: true);
        }
        catch (IOException)
        {
            // Backup is best-effort; never let it take the app down.
        }
    }

    private static void WriteAtomic<T>(string path, T value)
    {
        var tmp = path + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(value, JsonOptions));
        File.Move(tmp, path, overwrite: true);
    }
}
