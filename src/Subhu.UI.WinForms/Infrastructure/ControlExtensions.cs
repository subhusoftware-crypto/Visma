using System.Windows.Forms.Automation;

namespace Subhu.UI.WinForms.Infrastructure;

internal static class ControlExtensions
{
    public static float Scale(this Control control) => control.DeviceDpi / 96f;

    /// <summary>
    /// Keeps a measured size within the control's minimum and maximum. A control that overrides GetPreferredSize must
    /// do this itself, or layout panels place its neighbor on top of it.
    /// </summary>
    public static Size Constrain(this Control control, Size size)
    {
        var maximum = control.MaximumSize;
        var width = maximum.Width > 0 ? Math.Min(size.Width, maximum.Width) : size.Width;
        var height = maximum.Height > 0 ? Math.Min(size.Height, maximum.Height) : size.Height;
        return new Size(Math.Max(width, control.MinimumSize.Width), Math.Max(height, control.MinimumSize.Height));
    }

    /// <summary>Asks a running screen reader to speak a message. Does nothing when none is running.</summary>
    public static void Announce(this Control control, string message)
    {
        if (control.IsHandleCreated && message.Length > 0)
        {
            control.AccessibilityObject.RaiseAutomationNotification(
                AutomationNotificationKind.Other,
                AutomationNotificationProcessing.ImportantMostRecent,
                message);
        }
    }
}
