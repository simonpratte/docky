using Docky.Core.Configuration;

namespace Docky.Core.Tests.Configuration;

public sealed class ConfigStoreTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "DockyTests", Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    [Fact]
    public void SaveDock_ThenLoad_RoundTripsAllFields()
    {
        var store = new ConfigStore(_root);
        var dock = new DockConfig { Name = "Left dock", Monitor = @"\\.\DISPLAY2", Left = 12.5, Top = 1292 };

        store.SaveDock(dock);
        var loaded = Assert.Single(new ConfigStore(_root).LoadDocks());

        Assert.Equal(dock.Id, loaded.Id);
        Assert.Equal(dock.Name, loaded.Name);
        Assert.Equal(dock.Monitor, loaded.Monitor);
        Assert.Equal(dock.Left, loaded.Left);
        Assert.Equal(dock.Top, loaded.Top);
        Assert.Equal(ConfigMigrations.CurrentVersion, loaded.SchemaVersion);
    }

    [Fact]
    public void DockConfig_WithoutMonitorField_LoadsAsNull_ForLegacyAdoption()
    {
        Directory.CreateDirectory(Path.Combine(_root, "docks"));
        File.WriteAllText(
            Path.Combine(_root, "docks", "legacy.json"),
            """{ "schemaVersion": 1, "id": "7e57d004-2b97-0e7a-b45f-5387367791cd", "left": 100, "top": 200 }""");

        var loaded = Assert.Single(new ConfigStore(_root).LoadDocks());

        Assert.Null(loaded.Monitor);
        Assert.Equal(100, loaded.Left);
    }

    [Fact]
    public void AppConfig_SnapToEdges_DefaultsOn_AndRoundTrips()
    {
        var store = new ConfigStore(_root);

        Assert.True(store.LoadAppConfig().SnapToEdges); // no file yet: default

        store.SaveAppConfig(new AppConfig { SnapToEdges = false });
        Assert.False(new ConfigStore(_root).LoadAppConfig().SnapToEdges);
    }

    [Fact]
    public void SaveDock_WithItems_RoundTripsItems_AndWritesEnumsAsReadableStrings()
    {
        var store = new ConfigStore(_root);
        var dock = new DockConfig
        {
            Items =
            {
                new DockItem { Type = DockItemType.App, Target = @"C:\Windows\System32\notepad.exe" },
                new DockItem { Type = DockItemType.Divider },
                new DockItem { Type = DockItemType.Url, Target = "https://example.com", DisplayName = "Example" },
            },
        };

        store.SaveDock(dock);
        var loaded = Assert.Single(new ConfigStore(_root).LoadDocks());

        Assert.Equal(3, loaded.Items.Count);
        Assert.Equal(DockItemType.App, loaded.Items[0].Type);
        Assert.Equal(DockItemType.Divider, loaded.Items[1].Type);
        Assert.Equal(DockItemType.Url, loaded.Items[2].Type);
        Assert.Equal("https://example.com", loaded.Items[2].Target);

        var json = File.ReadAllText(Directory.GetFiles(Path.Combine(_root, "docks"), "*.json").Single());
        Assert.Contains("\"url\"", json); // human-editable config: enums as strings, not ints
    }

    [Fact]
    public void LoadDocks_FreshDirectory_ReturnsEmpty()
    {
        Assert.Empty(new ConfigStore(_root).LoadDocks());
    }

    [Fact]
    public void LoadDocks_CorruptFile_BacksItUpAndSkipsIt()
    {
        var store = new ConfigStore(_root);
        var corrupt = Path.Combine(_root, "docks", "broken.json");
        File.WriteAllText(corrupt, """{ "schemaVersion": 1, "name": "trunc""");

        var docks = store.LoadDocks();

        Assert.Empty(docks);
        Assert.False(File.Exists(corrupt));
        Assert.True(File.Exists(corrupt + ".bak"));
    }

    [Fact]
    public void LoadAppConfig_CorruptFile_ReturnsDefaultsAndBacksUp()
    {
        var store = new ConfigStore(_root);
        var path = Path.Combine(_root, "config.json");
        File.WriteAllText(path, "not json at all");

        var config = store.LoadAppConfig();

        Assert.Equal(ConfigMigrations.CurrentVersion, config.SchemaVersion);
        Assert.True(File.Exists(path + ".bak"));
    }

    [Fact]
    public void SaveDock_Twice_KeepsLatestAndLeavesNoTempFiles()
    {
        var store = new ConfigStore(_root);
        var dock = new DockConfig { Left = 100 };

        store.SaveDock(dock);
        dock.Left = 999;
        store.SaveDock(dock);

        var loaded = Assert.Single(store.LoadDocks());
        Assert.Equal(999, loaded.Left);
        Assert.Empty(Directory.GetFiles(Path.Combine(_root, "docks"), "*.tmp"));
    }

    [Fact]
    public void DeleteDock_ArchivesFileToTrash_AndLoadDocksNoLongerSeesIt()
    {
        var store = new ConfigStore(_root);
        var dock = new DockConfig { Name = "Doomed" };
        store.SaveDock(dock);

        store.DeleteDock(dock);

        Assert.Empty(store.LoadDocks());
        Assert.True(File.Exists(Path.Combine(_root, "docks", "trash", $"{dock.Id}.json")));
    }

    [Fact]
    public void DeleteDock_SameIdTwice_KeepsBothArchives()
    {
        var store = new ConfigStore(_root);
        var dock = new DockConfig();

        store.SaveDock(dock);
        store.DeleteDock(dock);
        store.SaveDock(dock); // recreated (e.g. user re-made it), deleted again
        store.DeleteDock(dock);

        Assert.Equal(2, Directory.GetFiles(Path.Combine(_root, "docks", "trash"), "*.json").Length);
    }

    [Fact]
    public void DeleteDock_FileMissing_IsANoOp()
    {
        var store = new ConfigStore(_root);

        store.DeleteDock(new DockConfig()); // never saved

        Assert.False(Directory.Exists(Path.Combine(_root, "docks", "trash")));
    }

    [Fact]
    public void DuplicateDock_CopiesEverything_WithFreshIdentities()
    {
        var source = new DockConfig
        {
            Name = "Original",
            Monitor = @"\\.\DISPLAY2",
            Left = 10,
            Top = 20,
            IconSize = 48,
            SizeMode = DockSizeMode.Fixed,
            FixedWidth = 700,
            Locked = true,
            Items = { new DockItem { Type = DockItemType.Url, Target = "https://example.com" } },
        };

        var clone = new ConfigStore(_root).DuplicateDock(source);

        Assert.NotEqual(source.Id, clone.Id);
        Assert.Equal("Original", clone.Name);
        Assert.Equal(source.Monitor, clone.Monitor);
        Assert.Equal(48, clone.IconSize);
        Assert.Equal(DockSizeMode.Fixed, clone.SizeMode);
        Assert.Equal(700, clone.FixedWidth);
        Assert.True(clone.Locked);
        var item = Assert.Single(clone.Items);
        Assert.Equal("https://example.com", item.Target);
        Assert.NotEqual(source.Items[0].Id, item.Id);
    }

    [Fact]
    public void LoadDocks_IgnoresTrashedDocks()
    {
        var store = new ConfigStore(_root);
        Directory.CreateDirectory(Path.Combine(_root, "docks", "trash"));
        File.WriteAllText(
            Path.Combine(_root, "docks", "trash", "old.json"),
            """{ "schemaVersion": 1, "name": "Trashed" }""");
        store.SaveDock(new DockConfig { Name = "Live" });

        var loaded = Assert.Single(store.LoadDocks());
        Assert.Equal("Live", loaded.Name);
    }

    [Fact]
    public void LoadDocks_OlderSchemaVersion_IsMigratedToCurrent()
    {
        var store = new ConfigStore(_root);
        var path = Path.Combine(_root, "docks", "old.json");
        File.WriteAllText(path, """{ "schemaVersion": 0, "id": "7e57ab1e-0000-0000-0000-000000000001", "name": "Old", "left": 5, "top": 6 }""");

        var loaded = Assert.Single(store.LoadDocks());

        Assert.Equal("Old", loaded.Name);
        Assert.Equal(ConfigMigrations.CurrentVersion, loaded.SchemaVersion);
    }
}
