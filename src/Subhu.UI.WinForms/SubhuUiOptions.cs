namespace Subhu.UI.WinForms;

/// <summary>The settings of <see cref="SubhuUI.Initialize"/>.</summary>
public sealed record SubhuUiOptions
{
    /// <summary>The colors of the application.</summary>
    public SubhuPalette Palette { get; set; } = SubhuPalette.Light;

    /// <summary>How much space controls take.</summary>
    public SubhuDensity Density { get; set; } = SubhuDensity.Compact;

    /// <summary>The font of forms that do not set their own. When it is not installed, Segoe UI is used.</summary>
    public string FontFamily { get; set; } = "Bookman Old Style";

    /// <summary>The font size in points. Windows scales it with the DPI of the screen.</summary>
    public float FontSize { get; set; } = 11f;

    /// <summary>
    /// Whether Enter moves to the next control and Shift+Enter to the previous one. Text areas keep Enter for a new line.
    /// </summary>
    public bool EnableKeyboardNavigation { get; set; } = true;

    /// <summary>Whether the editor with the focus has a tinted background. Not used in Windows contrast themes.</summary>
    public bool EnableFocusAppearance { get; set; } = true;
}
