using System.Runtime.InteropServices;

namespace Subhu.UI.WinForms.Checks;

/// <summary>
/// Sends keys to the focused control of this thread. The keys go through the message loop like real ones, but no other
/// program can receive them.
/// </summary>
internal static partial class Keyboard
{
    private const int KeyDown = 0x0100;
    private const int KeyUp = 0x0101;

    public static void Press(Keys key)
    {
        SetModifiers(key);
        var focus = GetFocus();
        if (focus == 0)
        {
            throw new InvalidOperationException("No control has the focus.");
        }

        PostMessage(focus, KeyDown, (int)(key & Keys.KeyCode), 1);
        Application.DoEvents();
        PostMessage(focus, KeyUp, (int)(key & Keys.KeyCode), unchecked((nint)0xC0000001));
        Application.DoEvents();
        SetModifiers(Keys.None);
    }

    private static void SetModifiers(Keys key)
    {
        var state = new byte[256];
        state[(int)Keys.ControlKey] = (byte)(key.HasFlag(Keys.Control) ? 0x80 : 0);
        state[(int)Keys.ShiftKey] = (byte)(key.HasFlag(Keys.Shift) ? 0x80 : 0);
        SetKeyboardState(state);
    }

    [LibraryImport("user32.dll")]
    private static partial nint GetFocus();

    [LibraryImport("user32.dll", EntryPoint = "PostMessageW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool PostMessage(nint window, int message, nint wParam, nint lParam);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetKeyboardState(byte[] state);
}
