using System.Globalization;

namespace Subhu.UI;

/// <summary>How much space controls take.</summary>
public enum SubhuDensity
{
    /// <summary>The default size.</summary>
    Comfortable,

    /// <summary>A smaller size for forms with many fields.</summary>
    Compact,
}

/// <summary>Control sizes in logical pixels (96 DPI on Windows, CSS pixels in a browser).</summary>
public sealed record SubhuMetrics
{
    private static readonly SubhuMetrics Comfortable = new();

    private static readonly SubhuMetrics Compact = new()
    {
        ControlHeight = 26,
        HorizontalPadding = 8,
        CornerRadius = 3,
        Spacing = 6,
    };

    /// <summary>The height of single-line editors and buttons.</summary>
    public int ControlHeight { get; init; } = 32;

    /// <summary>The space between a control's outline and its content.</summary>
    public int HorizontalPadding { get; init; } = 10;

    /// <summary>The corner radius of controls.</summary>
    public int CornerRadius { get; init; } = 4;

    /// <summary>The space between related elements.</summary>
    public int Spacing { get; init; } = 8;

    /// <summary>Returns the built-in sizes for a density.</summary>
    /// <param name="density">The density to look up.</param>
    public static SubhuMetrics For(SubhuDensity density) => density == SubhuDensity.Compact ? Compact : Comfortable;

    /// <summary>Returns the sizes as CSS custom property declarations, each ending in a semicolon.</summary>
    public string ToCssVariables() => string.Create(
        CultureInfo.InvariantCulture,
        $"--vui-control-height:{ControlHeight}px;--vui-padding:{HorizontalPadding}px;--vui-radius:{CornerRadius}px;--vui-spacing:{Spacing}px;");
}
