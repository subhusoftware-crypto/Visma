using System.ComponentModel;
using DevExpress.XtraEditors;
using Subhu.UI.WinForms.Behaviors;

namespace Subhu.UI.WinForms.Controls;

/// <summary>A single-line text editor.</summary>
[ToolboxItem(true)]
[Description("A single-line text editor.")]
public class SubhuTextEdit : TextEdit
{
    /// <summary>Creates the editor.</summary>
    public SubhuTextEdit() => EditorDefaults.Attach(this);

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
        if (!EntryShortcuts || !EntryShortcutKeys.HandleKeyDown(this, e))
        {
            base.OnKeyDown(e);
        }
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
