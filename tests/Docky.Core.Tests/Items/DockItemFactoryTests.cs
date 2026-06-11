using Docky.Core.Configuration;
using Docky.Core.Items;

namespace Docky.Core.Tests.Items;

public sealed class DockItemFactoryTests
{
    private sealed class FakeProbe : IFileSystemProbe
    {
        public HashSet<string> Files { get; } = new(StringComparer.OrdinalIgnoreCase);
        public HashSet<string> Directories { get; } = new(StringComparer.OrdinalIgnoreCase);
        public bool FileExists(string path) => Files.Contains(path);
        public bool DirectoryExists(string path) => Directories.Contains(path);
    }

    private readonly FakeProbe _fs = new();

    [Theory]
    [InlineData("https://github.com")]
    [InlineData("http://example.com")]
    [InlineData("https://example.com/search?q=docky&page=2")] // query string survives
    public void Urls_AreInferredAsUrl(string raw)
    {
        var item = DockItemFactory.FromString(raw, _fs);
        Assert.NotNull(item);
        Assert.Equal(DockItemType.Url, item.Type);
        Assert.Equal(raw, item.Target);
    }

    [Fact]
    public void BareWwwHost_GetsHttpsPrefix()
    {
        var item = DockItemFactory.FromString("www.example.com", _fs);
        Assert.NotNull(item);
        Assert.Equal(DockItemType.Url, item.Type);
        Assert.Equal("https://www.example.com", item.Target);
    }

    [Theory]
    [InlineData(@"C:\Users\someone\Documents")]
    [InlineData(@"\\server\share\team")] // UNC path
    public void ExistingDirectories_AreInferredAsFolder(string path)
    {
        _fs.Directories.Add(path);
        var item = DockItemFactory.FromString(path, _fs);
        Assert.NotNull(item);
        Assert.Equal(DockItemType.Folder, item.Type);
    }

    [Theory]
    [InlineData(@"C:\Tools\app.exe")]
    [InlineData(@"C:\Tools\APP.EXE")]
    [InlineData(@"C:\Users\someone\Desktop\My Folder Shortcut.lnk")] // lnk-to-folder still launches via shell
    public void ExecutablesAndShortcuts_AreInferredAsApp(string path)
    {
        _fs.Files.Add(path);
        var item = DockItemFactory.FromString(path, _fs);
        Assert.NotNull(item);
        Assert.Equal(DockItemType.App, item.Type);
    }

    [Fact]
    public void ExistingDocument_IsInferredAsFile()
    {
        _fs.Files.Add(@"C:\notes\todo.txt");
        var item = DockItemFactory.FromString(@"C:\notes\todo.txt", _fs);
        Assert.NotNull(item);
        Assert.Equal(DockItemType.File, item.Type);
    }

    [Fact]
    public void QuotedPath_IsUnwrapped()
    {
        _fs.Files.Add(@"C:\notes\todo.txt");
        var item = DockItemFactory.FromString("\"C:\\notes\\todo.txt\"", _fs);
        Assert.NotNull(item);
        Assert.Equal(@"C:\notes\todo.txt", item.Target);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(@"C:\does\not\exist.txt")]
    [InlineData("not a path or url")]
    public void Unresolvable_ReturnsNull(string raw)
    {
        Assert.Null(DockItemFactory.FromString(raw, _fs));
    }
}
