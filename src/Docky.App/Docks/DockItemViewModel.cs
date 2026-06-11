using System.IO;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using Docky.Core.Configuration;

namespace Docky.App.Docks;

public sealed partial class DockItemViewModel : ObservableObject
{
    public DockItemViewModel(DockItem model, double iconSize)
    {
        Model = model;
        IconSize = iconSize;
    }

    public DockItem Model { get; }
    public double IconSize { get; }

    public string DisplayName =>
        !string.IsNullOrWhiteSpace(Model.DisplayName) ? Model.DisplayName : DeriveDisplayName(Model);

    [ObservableProperty]
    private ImageSource? _icon;

    private static string DeriveDisplayName(DockItem item)
    {
        if (item.Type == DockItemType.Url && Uri.TryCreate(item.Target, UriKind.Absolute, out var uri))
        {
            return uri.Host;
        }

        var name = Path.GetFileNameWithoutExtension(item.Target);
        return string.IsNullOrEmpty(name) ? item.Target : name;
    }
}
