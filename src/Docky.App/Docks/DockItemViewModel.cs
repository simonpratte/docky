using System.IO;
using System.Windows;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using Docky.Core.Configuration;

namespace Docky.App.Docks;

public sealed partial class DockItemViewModel : ObservableObject
{
    private const double ItemPadding = 8;
    private const double DividerSlotWidth = 14;

    public DockItemViewModel(DockItem model, double iconSize)
    {
        Model = model;
        IconSize = iconSize;
    }

    public DockItem Model { get; }
    public double IconSize { get; }

    public bool IsDivider => Model.Type == DockItemType.Divider;
    public double SlotWidth => IsDivider ? DividerSlotWidth : IconSize + ItemPadding * 2;
    public double SlotHeight => IconSize + ItemPadding * 2;
    public Visibility IconVisibility => IsDivider ? Visibility.Collapsed : Visibility.Visible;
    public Visibility DividerVisibility => IsDivider ? Visibility.Visible : Visibility.Collapsed;

    /// <summary>Null for dividers, which suppresses the tooltip entirely.</summary>
    public string? DisplayName => IsDivider
        ? null
        : !string.IsNullOrWhiteSpace(Model.DisplayName) ? Model.DisplayName : DeriveDisplayName(Model);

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
