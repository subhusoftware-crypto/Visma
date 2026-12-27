using System.Runtime.InteropServices;

namespace Subhu.UI.WinForms.Infrastructure;

internal static class NativeMethods
{
    /// <summary>The style of a window that is set to visible.</summary>
    public const int Visible = 0x10000000;

    private const int WindowStyle = -16;
    private const int SetFontMessage = 0x0030;
    private const int UseImmersiveDarkMode = 20;

    /// <summary>
    /// Whether a control itself is set to visible. <see cref="Control.Visible"/> is also false when a parent is hidden, which is
    /// the case on every tab page that is not open.
    /// </summary>
    public static bool HasVisibleStyle(Control control) => (GetWindowLong(control.Handle, WindowStyle) & Visible) != 0;

    /// <summary>Gives a control that paints itself its font, so that Windows measures with it.</summary>
    public static void SetFont(Control control, nint font) => SendMessage(control.Handle, SetFontMessage, font, 1);

    /// <summary>Older versions of Windows 10 do not know the setting and ignore it.</summary>
    public static void SetDarkTitleBar(Form form, bool isDark)
    {
        var value = isDark ? 1 : 0;
        _ = DwmSetWindowAttribute(form.Handle, UseImmersiveDarkMode, ref value, sizeof(int));
    }

    /// <summary>Gives a native scroll bar dark or light colors. Versions of Windows without the dark colors keep the light ones.</summary>
    public static void SetDarkScrollBar(ScrollBar bar, bool isDark) =>
        _ = SetWindowTheme(bar.Handle, isDark ? "DarkMode_Explorer" : null, null);

    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
    private static extern int SetWindowTheme(nint window, string? name, string? classes);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
    private static extern int GetWindowLong(nint window, int index);

    [DllImport("user32.dll", EntryPoint = "SendMessageW")]
    private static extern nint SendMessage(nint window, int message, nint wParam, nint lParam);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool HideCaret(nint window);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool ShowCaret(nint window);

    [DllImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool DeleteObject(nint handle);

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(nint window, int attribute, ref int value, int size);
}

/// <summary>The Windows handle of a font.</summary>
internal sealed class FontHandle : SafeHandle
{
    public FontHandle(Font font)
        : base(0, ownsHandle: true) => SetHandle(font.ToHfont());

    public override bool IsInvalid => handle == 0;

    protected override bool ReleaseHandle() => NativeMethods.DeleteObject(handle);
}
