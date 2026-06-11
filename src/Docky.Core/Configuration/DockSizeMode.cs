namespace Docky.Core.Configuration;

/// <summary>How a dock's main-axis length is determined (FR-4).</summary>
public enum DockSizeMode
{
    /// <summary>Exactly as wide as its content.</summary>
    AutoFit,

    /// <summary>A percentage of the home monitor's work area.</summary>
    Percentage,

    /// <summary>A stored DIP length, adjustable by edge-drag in edit mode.</summary>
    Fixed,
}
