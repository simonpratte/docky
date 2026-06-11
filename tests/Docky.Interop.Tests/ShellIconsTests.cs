using Docky.Interop;

namespace Docky.Interop.Tests;

// Interop smoke tests: these exercise real shell APIs and require a real Windows session.
public sealed class ShellIconsTests
{
    [Fact]
    public void GetIcon_Notepad_ReturnsPlausibleBitmap()
    {
        var icon = ShellIcons.GetIcon(@"C:\Windows\System32\notepad.exe", 32);

        Assert.NotNull(icon);
        Assert.True(icon.Value.Width >= 16, $"Width was {icon.Value.Width}");
        Assert.Equal(icon.Value.Width * 4, icon.Value.Stride);
        Assert.Contains(icon.Value.PixelsBgra, b => b != 0); // not a blank bitmap
    }

    [Fact]
    public void GetIcon_Folder_ReturnsBitmap()
    {
        Assert.NotNull(ShellIcons.GetIcon(@"C:\Windows", 32));
    }

    [Fact]
    public void GetIcon_MissingPath_ReturnsNull()
    {
        Assert.Null(ShellIcons.GetIcon(@"C:\definitely\not\a\real\path.exe", 32));
    }
}
