using Microsoft.Win32;

namespace Subhu.UI.WinForms.Infrastructure;

/// <summary>
/// Applies the theme when a control is created, and again on theme changes while it has a window. The static event would
/// otherwise keep every control that was ever created alive.
/// </summary>
internal static class ThemeSubscription
{
    /// <summary>Call it at the end of the constructor.</summary>
    public static void Attach(Control control, Action apply)
    {
        var applied = Current(control);
        EventHandler themeChanged = (_, _) => Apply();
        UserPreferenceChangedEventHandler preferenceChanged = (_, e) =>
        {
            if (e.Category is UserPreferenceCategory.Accessibility or UserPreferenceCategory.Color && control.IsHandleCreated)
            {
                control.BeginInvoke(Apply);
            }
        };

        control.HandleCreated += (_, _) =>
        {
            SubhuTheme.Changed += themeChanged;
            SystemEvents.UserPreferenceChanged += preferenceChanged;

            // Only when something changed since then. On a large form, every needless change of size repeats the whole layout.
            if (applied != Current(control))
            {
                Apply();
            }
        };
        control.HandleDestroyed += (_, _) =>
        {
            SubhuTheme.Changed -= themeChanged;
            SystemEvents.UserPreferenceChanged -= preferenceChanged;
        };
        Apply();

        void Apply()
        {
            applied = Current(control);
            apply();
        }
    }

    private static (SubhuPalette, SubhuDensity, bool, int) Current(Control control) =>
        (SubhuTheme.Palette, SubhuTheme.Density, SystemInformation.HighContrast, control.DeviceDpi);
}
