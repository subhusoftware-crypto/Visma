using System.Globalization;

namespace Subhu.UI.WinForms.Infrastructure;

/// <summary>Ctrl+U, Ctrl+L and Ctrl+P change the case of the text. A space cannot be the first character.</summary>
internal static class EntryShortcutKeys
{
    /// <summary>Returns whether the key was used.</summary>
    public static bool HandleKeyDown(TextBoxBase editor, KeyEventArgs e)
    {
        // Ctrl+Alt is AltGr on many keyboards, so only Ctrl alone counts.
        if (editor.ReadOnly || e.Modifiers != Keys.Control)
        {
            return false;
        }

        var culture = CultureInfo.CurrentCulture;
        var text = editor.Text;
        string? changed = e.KeyCode switch
        {
            Keys.U => text.ToUpper(culture),
            Keys.L => text.ToLower(culture),
            // ToTitleCase leaves words in capitals alone, so make them lower case first.
            Keys.P => culture.TextInfo.ToTitleCase(text.ToLower(culture)),
            _ => null,
        };
        if (changed is null)
        {
            return false;
        }

        if (changed != text)
        {
            editor.Text = changed;
        }

        editor.Select(editor.TextLength, 0);
        e.SuppressKeyPress = true;
        return true;
    }

    public static void HandleKeyPress(TextBoxBase editor, KeyPressEventArgs e)
    {
        if (e.KeyChar == ' ' && editor.SelectionStart == 0)
        {
            e.Handled = true;
        }
    }
}
