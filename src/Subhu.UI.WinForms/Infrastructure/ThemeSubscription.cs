using Microsoft.Win32;

namespace Subhu.UI.WinForms.Infrastructure;

/// <summary>
/// Calls back on theme changes while the control has a window handle. The static event would otherwise keep
/// every control that was ever created alive.
/// </summary>
internal static class ThemeSubscription
{
    public static void Attach(Control control, Action onChanged)
    {
        EventHandler themeChanged = (_, _) => onChanged();
        UserPreferenceChangedEventHandler preferenceChanged = (_, e) =>
        {
            if (e.Category is UserPreferenceCategory.Accessibility or UserPreferenceCategory.Color && control.IsHandleCreated)
            {
                control.BeginInvoke(onChanged);
            }
        };

        control.HandleCreated += (_, _) =>
        {
            SubhuTheme.Changed += themeChanged;
            SystemEvents.UserPreferenceChanged += preferenceChanged;
            onChanged();
        };
        control.HandleDestroyed += (_, _) =>
        {
            SubhuTheme.Changed -= themeChanged;
            SystemEvents.UserPreferenceChanged -= preferenceChanged;
        };
    }
}
