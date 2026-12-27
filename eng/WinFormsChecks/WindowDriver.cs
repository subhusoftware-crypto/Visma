using System.Runtime.InteropServices;

namespace Subhu.UI.WinForms.Checks;

/// <summary>
/// Sends keys and clicks to the controls of this thread, and takes pictures of its windows. The input goes through the message
/// loop like real input, but no other program can receive it.
/// </summary>
internal static partial class WindowDriver
{
    private const int KeyDown = 0x0100;
    private const int KeyUp = 0x0101;
    private const int SystemKeyDown = 0x0104;
    private const int SystemKeyUp = 0x0105;
    private const int LeftButtonDown = 0x0201;
    private const int LeftButtonUp = 0x0202;

    public static void Press(Keys key)
    {
        SetModifiers(key);
        var focus = GetFocus();
        if (focus == 0)
        {
            throw new InvalidOperationException("No control has the focus.");
        }

        // With Alt, Windows sends other messages, and bit 29 says that Alt is down.
        var isAlt = key.HasFlag(Keys.Alt);
        nint context = isAlt ? 1 << 29 : 0;
        PostMessage(focus, isAlt ? SystemKeyDown : KeyDown, (int)(key & Keys.KeyCode), 1 | context);
        Application.DoEvents();
        PostMessage(focus, isAlt ? SystemKeyUp : KeyUp, (int)(key & Keys.KeyCode), unchecked((nint)0xC0000001) | context);
        Application.DoEvents();
        SetModifiers(Keys.None);
    }

    /// <summary>Clicks a point in a control with the left mouse button. The real pointer does not move.</summary>
    public static void Click(Control control, Point point)
    {
        var position = (point.Y << 16) | point.X;
        PostMessage(control.Handle, LeftButtonDown, 1, position);
        PostMessage(control.Handle, LeftButtonUp, 0, position);
        Application.DoEvents();
    }

    /// <summary>
    /// Copies what Windows shows for a form. Windows does not paint outside the screen, so the form moves to the screen, behind
    /// all other windows.
    /// </summary>
    public static void Capture(Form form, Bitmap picture)
    {
        const int Bottom = 1;
        const int NoSizeNoActivate = 0x0011;
        const int RenderFullContent = 2;
        SetWindowPos(form.Handle, Bottom, 0, 0, 0, 0, NoSizeNoActivate);
        form.Refresh();
        Application.DoEvents();
        Thread.Sleep(200); // The desktop is composed a little later.
        using var graphics = Graphics.FromImage(picture);
        var context = graphics.GetHdc();
        var isCopied = PrintWindow(form.Handle, context, RenderFullContent);
        graphics.ReleaseHdc(context);
        if (!isCopied)
        {
            throw new InvalidOperationException("The picture could not be taken.");
        }
    }

    /// <summary>Copies the inside of a control as it was last painted, without the text cursor.</summary>
    public static Bitmap Copy(Control control)
    {
        const int CopySource = 0x00CC0020;
        control.Update();
        HideCaret(control.Handle);
        var picture = new Bitmap(control.ClientSize.Width, control.ClientSize.Height);
        using var source = control.CreateGraphics();
        using var target = Graphics.FromImage(picture);
        var from = source.GetHdc();
        var to = target.GetHdc();
        BitBlt(to, 0, 0, picture.Width, picture.Height, from, 0, 0, CopySource);
        target.ReleaseHdc(to);
        source.ReleaseHdc(from);
        ShowCaret(control.Handle);
        return picture;
    }

    private static void SetModifiers(Keys key)
    {
        var state = new byte[256];
        state[(int)Keys.ControlKey] = (byte)(key.HasFlag(Keys.Control) ? 0x80 : 0);
        state[(int)Keys.ShiftKey] = (byte)(key.HasFlag(Keys.Shift) ? 0x80 : 0);
        state[(int)Keys.Menu] = (byte)(key.HasFlag(Keys.Alt) ? 0x80 : 0);
        SetKeyboardState(state);
    }

    [LibraryImport("user32.dll")]
    private static partial nint GetFocus();

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool HideCaret(nint window);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool ShowCaret(nint window);

    [LibraryImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool BitBlt(nint target, int x, int y, int width, int height, nint source, int fromX, int fromY, int operation);

    [LibraryImport("user32.dll", EntryPoint = "PostMessageW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool PostMessage(nint window, int message, nint wParam, nint lParam);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool PrintWindow(nint window, nint context, int flags);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetWindowPos(nint window, nint after, int x, int y, int width, int height, int flags);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetKeyboardState(byte[] state);
}
