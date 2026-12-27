namespace Subhu.UI.WinForms.Infrastructure;

/// <summary>The active palette as GDI+ colors. Windows contrast themes replace it with system colors.</summary>
internal static class ThemeColors
{
    private static readonly Color FocusLight = Color.FromArgb(255, 248, 214);
    private static readonly Color FocusDark = Color.FromArgb(64, 60, 36);

    private static bool HighContrast => SystemInformation.HighContrast;

    public static Color Background => HighContrast ? SystemColors.Control : ToColor(SubhuTheme.Palette.Background);
    public static Color Surface => HighContrast ? SystemColors.Window : ToColor(SubhuTheme.Palette.Surface);
    public static Color Text => HighContrast ? SystemColors.WindowText : ToColor(SubhuTheme.Palette.Text);
    public static Color TextMuted => HighContrast ? SystemColors.WindowText : ToColor(SubhuTheme.Palette.TextMuted);
    public static Color Border => HighContrast ? SystemColors.WindowText : ToColor(SubhuTheme.Palette.Border);
    public static Color BorderStrong => HighContrast ? SystemColors.WindowText : ToColor(SubhuTheme.Palette.BorderStrong);
    public static Color Accent => HighContrast ? SystemColors.Highlight : ToColor(SubhuTheme.Palette.Accent);
    public static Color AccentHover => HighContrast ? SystemColors.Highlight : ToColor(SubhuTheme.Palette.AccentHover);
    public static Color AccentSubtle => HighContrast ? SystemColors.Highlight : ToColor(SubhuTheme.Palette.AccentSubtle);
    public static Color OnAccent => HighContrast ? SystemColors.HighlightText : ToColor(SubhuTheme.Palette.OnAccent);
    public static Color SelectedText => HighContrast ? SystemColors.HighlightText : ToColor(SubhuTheme.Palette.Text);
    public static Color DisabledSurface => HighContrast ? SystemColors.Control : ToColor(SubhuTheme.Palette.DisabledSurface);
    public static Color DisabledText => HighContrast ? SystemColors.GrayText : ToColor(SubhuTheme.Palette.DisabledText);
    public static Color Error => HighContrast ? SystemColors.Highlight : ToColor(SubhuTheme.Palette.Error);

    /// <summary>The background of an editor that the user can change.</summary>
    public static Color EditorSurface(bool hasFocus) =>
        !hasFocus || HighContrast || !SubhuUI.TintsFocus ? Surface : SubhuTheme.Palette.IsDark ? FocusDark : FocusLight;

    public static Color ForSeverity(SubhuSeverity severity) =>
        HighContrast ? SystemColors.Highlight : ToColor(SubhuTheme.Palette.ForSeverity(severity));

    private static Color ToColor(SubhuColor color) => Color.FromArgb(color.R, color.G, color.B);
}
