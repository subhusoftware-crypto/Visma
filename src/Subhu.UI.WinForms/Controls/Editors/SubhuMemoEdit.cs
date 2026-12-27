using System.ComponentModel;
using DevExpress.XtraEditors;
using Subhu.UI.WinForms.Behaviors;

namespace Subhu.UI.WinForms.Controls;

/// <summary>A multiline text editor. Enter starts a new line.</summary>
[ToolboxItem(true)]
[Description("A multiline text editor.")]
public class SubhuMemoEdit : MemoEdit
{
    /// <summary>Creates the editor.</summary>
    public SubhuMemoEdit()
    {
        EditorDefaults.Attach(this);
        EnterMoveNextControl = false;
    }

    /// <summary>
    /// Whether Ctrl+U, Ctrl+L and Ctrl+P change the text to upper, lower and title case. The text is also selected on entry,
    /// and it cannot start with a space.
    /// </summary>
    [Category("Subhu UI")]
    [DefaultValue(false)]
    [Description("Ctrl+U, Ctrl+L and Ctrl+P change the case. The text is selected on entry and cannot start with a space.")]
    public bool EntryShortcuts { get; set; }

    /// <inheritdoc/>
    protected override void OnEnter(EventArgs e)
    {
        base.OnEnter(e);
        if (EntryShortcuts)
        {
            SelectAll();
        }
    }

    /// <inheritdoc/>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (EntryShortcuts)
        {
            // After Shift+Tab the caret of the selected text is on the first line, so End would stay on that line.
            if (e.KeyData == Keys.End && SelectionLength > 0 && SelectionLength == Text.Length)
            {
                Select(Text.Length, 0);
                e.SuppressKeyPress = true;
                return;
            }

            if (EntryShortcutKeys.HandleKeyDown(this, e))
            {
                return;
            }
        }

        base.OnKeyDown(e);
    }

    /// <inheritdoc/>
    protected override void OnKeyPress(KeyPressEventArgs e)
    {
        if (EntryShortcuts)
        {
            EntryShortcutKeys.HandleKeyPress(this, e);
        }

        base.OnKeyPress(e);
    }
}
