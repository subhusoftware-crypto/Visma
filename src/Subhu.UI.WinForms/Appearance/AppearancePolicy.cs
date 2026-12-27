using DevExpress.LookAndFeel;
using DevExpress.Utils.Frames;

namespace Subhu.UI.WinForms.Appearance;

/// <summary>The colors that the framework adds to the skin. All other colors come from the skin.</summary>
internal static class AppearancePolicy
{
    internal const string SkinName = "WXI";

    private static readonly Color FocusLight = Color.FromArgb(255, 248, 214);
    private static readonly Color FocusDark = Color.FromArgb(64, 60, 36);

    internal static string PaletteFor(SubhuTheme theme) => theme switch
    {
        SubhuTheme.Standard => "Calmness",
        SubhuTheme.Light => "Clearness",
        _ => "Darkness",
    };

    /// <summary>The background of the editor with the focus.</summary>
    internal static Color FocusBackColor => FrameHelper.IsDarkSkin(UserLookAndFeel.Default) ? FocusDark : FocusLight;

    internal static bool IsFocusBackColor(Color color) => color == FocusLight || color == FocusDark;

    /// <summary>The caption colors of group boxes, or <see langword="null"/> when the skin paints them.</summary>
    internal static (Color Back, Color Fore)? GroupCaption =>
        SubhuUI.IsInitialized && SubhuUI.Active.Theme == SubhuTheme.Standard && !SystemInformation.HighContrast
            ? (Color.DarkSlateBlue, Color.White)
            : null;
}
