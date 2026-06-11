using System.Text.Json.Nodes;
using Docky.Core.Configuration;

namespace Docky.Core.Tests.Configuration;

public sealed class ConfigMigrationsTests
{
    [Fact]
    public void Migrate_AppliesStepsInOrder_AndStampsTargetVersion()
    {
        var root = new JsonObject { ["schemaVersion"] = 0, ["trail"] = "" };
        var steps = new Dictionary<int, Action<JsonObject>>
        {
            [0] = r => r["trail"] = r["trail"]!.GetValue<string>() + "a",
            [1] = r => r["trail"] = r["trail"]!.GetValue<string>() + "b",
        };

        ConfigMigrations.Migrate(root, targetVersion: 2, steps);

        Assert.Equal("ab", root["trail"]!.GetValue<string>());
        Assert.Equal(2, root["schemaVersion"]!.GetValue<int>());
    }

    [Fact]
    public void Migrate_MissingVersion_TreatedAsZero()
    {
        var root = new JsonObject();
        var applied = false;
        var steps = new Dictionary<int, Action<JsonObject>> { [0] = _ => applied = true };

        ConfigMigrations.Migrate(root, targetVersion: 1, steps);

        Assert.True(applied);
        Assert.Equal(1, root["schemaVersion"]!.GetValue<int>());
    }

    [Fact]
    public void Migrate_AlreadyCurrent_AppliesNothing()
    {
        var root = new JsonObject { ["schemaVersion"] = 1 };
        var steps = new Dictionary<int, Action<JsonObject>> { [0] = _ => Assert.Fail("Step 0 must not run.") };

        ConfigMigrations.Migrate(root, targetVersion: 1, steps);

        Assert.Equal(1, root["schemaVersion"]!.GetValue<int>());
    }
}
