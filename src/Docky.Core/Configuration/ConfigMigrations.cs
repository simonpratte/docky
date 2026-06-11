using System.Text.Json.Nodes;

namespace Docky.Core.Configuration;

/// <summary>
/// Schema-version migration dispatch (FR-33). A step keyed N transforms a version-N
/// document into version N+1. Files with a missing version are treated as version 0.
/// </summary>
public static class ConfigMigrations
{
    public const int CurrentVersion = 1;

    // No real migrations yet; 0 -> 1 is the identity (version stamp only).
    private static readonly IReadOnlyDictionary<int, Action<JsonObject>> Steps =
        new Dictionary<int, Action<JsonObject>>();

    public static void MigrateToCurrent(JsonObject root) => Migrate(root, CurrentVersion, Steps);

    /// <summary>Dispatch loop, exposed with injectable steps so it stays testable before real migrations exist.</summary>
    public static void Migrate(JsonObject root, int targetVersion, IReadOnlyDictionary<int, Action<JsonObject>> steps)
    {
        var version = root["schemaVersion"]?.GetValue<int>() ?? 0;
        while (version < targetVersion)
        {
            if (steps.TryGetValue(version, out var step))
            {
                step(root);
            }
            version++;
        }

        root["schemaVersion"] = targetVersion;
    }
}
