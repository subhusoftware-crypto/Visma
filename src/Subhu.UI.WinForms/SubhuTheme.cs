namespace Subhu.UI.WinForms;

/// <summary>
/// The palette and density used by all Subhu controls in the application. Change it on the UI thread.
/// </summary>
public static class SubhuTheme
{
    /// <summary>Raised after <see cref="Apply"/> changes the theme.</summary>
    public static event EventHandler? Changed;

    /// <summary>The active palette.</summary>
    public static SubhuPalette Palette { get; private set; } = SubhuPalette.Light;

    /// <summary>The active density.</summary>
    public static SubhuDensity Density { get; private set; } = SubhuDensity.Comfortable;

    /// <summary>The sizes for the active density, in logical pixels.</summary>
    public static SubhuMetrics Metrics => SubhuMetrics.For(Density);

    /// <summary>
    /// Changes the theme and updates every open Subhu control. Standard controls keep their own colors; call
    /// <see cref="Application.SetColorMode(SystemColorMode)"/> at startup to darken them as well.
    /// </summary>
    /// <param name="palette">The palette to use.</param>
    /// <param name="density">The density to use.</param>
    public static void Apply(SubhuPalette palette, SubhuDensity density = SubhuDensity.Comfortable)
    {
        ArgumentNullException.ThrowIfNull(palette);
        Palette = palette;
        Density = density;
        Changed?.Invoke(null, EventArgs.Empty);
    }
}
