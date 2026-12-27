namespace Subhu.UI.WinForms;

/// <summary>The built-in looks of the framework.</summary>
public enum SubhuTheme
{
    /// <summary>A light skin with dark blue group captions.</summary>
    Standard,

    /// <summary>A light skin. Group captions follow the skin.</summary>
    Light,

    /// <summary>A dark skin. Group captions follow the skin.</summary>
    Dark,
}

/// <summary>The settings of <see cref="SubhuUI.Initialize"/>.</summary>
public sealed record SubhuUiOptions
{
    /// <summary>The colors of the application.</summary>
    public SubhuTheme Theme { get; set; } = SubhuTheme.Standard;

    /// <summary>How much space controls take.</summary>
    public SubhuDensity Density { get; set; } = SubhuDensity.Compact;

    /// <summary>The font of all controls. When it is not installed, Segoe UI is used.</summary>
    public string FontFamily { get; set; } = "Bookman Old Style";

    /// <summary>The font size in points. Windows scales it with the DPI of the screen.</summary>
    public float FontSize { get; set; } = 11f;

    /// <summary>
    /// Whether Enter moves to the next editor and Shift+Enter to the previous one. It applies to editors created after the call. Multiline editors keep Enter
    /// for a new line.
    /// </summary>
    public bool EnableKeyboardNavigation { get; set; } = true;

    /// <summary>Whether the editor with the focus has a tinted background.</summary>
    public bool EnableFocusAppearance { get; set; } = true;
}
