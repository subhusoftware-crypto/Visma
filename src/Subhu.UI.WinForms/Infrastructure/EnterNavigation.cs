namespace Subhu.UI.WinForms.Infrastructure;

/// <summary>Moves the focus with Enter and Shift+Enter, by the same rules as Tab.</summary>
internal static class EnterNavigation
{
    /// <summary>Returns whether the key was used. Controls call it from <c>ProcessDialogKey</c>.</summary>
    public static bool TryMove(Control control, Keys keyData)
    {
        if (keyData is not (Keys.Enter or (Keys.Shift | Keys.Enter)) || !SubhuUI.MovesOnEnter(control))
        {
            return false;
        }

        var root = control.FindForm() ?? control.TopLevelControl;
        root?.SelectNextControl(control, forward: keyData == Keys.Enter, tabStopOnly: true, nested: true, wrap: true);
        return true;
    }
}
