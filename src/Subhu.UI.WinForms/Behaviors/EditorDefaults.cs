using DevExpress.XtraEditors;
using Subhu.UI.WinForms.Appearance;

namespace Subhu.UI.WinForms.Behaviors;

/// <summary>The behavior that all editors share. Editors call <see cref="Attach"/> in their constructor.</summary>
internal static class EditorDefaults
{
    internal static void Attach(BaseEdit editor, bool tintOnFocus = true)
    {
        // Not in the designer: it would write the value into the form's code.
        if (SubhuUI.IsInitialized && SubhuUI.Active.EnableKeyboardNavigation)
        {
            editor.EnterMoveNextControl = true;
        }

        // Static handlers on the editor's own events do not keep the editor alive.
        editor.KeyDown += OnKeyDown;
        if (tintOnFocus)
        {
            editor.Enter += OnEnter;
        }
    }

    // DevExpress moves forward on Enter, but does nothing on Shift+Enter.
    private static void OnKeyDown(object? sender, KeyEventArgs e)
    {
        var editor = (BaseEdit)sender!;
        if (e.Handled || e.KeyData != (Keys.Shift | Keys.Enter) || !editor.EnterMoveNextControl || editor is PopupBaseEdit { IsPopupOpen: true })
        {
            return;
        }

        editor.FindForm()?.SelectNextControl(editor, forward: false, tabStopOnly: true, nested: true, wrap: true);
        e.SuppressKeyPress = true;
    }

    // The color is set on entry, because the theme can change after the editor was created.
    private static void OnEnter(object? sender, EventArgs e)
    {
        var appearance = ((BaseEdit)sender!).Properties.AppearanceFocused;
        var isOurs = AppearancePolicy.IsFocusBackColor(appearance.BackColor);
        if (appearance.Options.UseBackColor && !isOurs)
        {
            return; // The application chose its own color.
        }

        if (SubhuUI.IsInitialized && SubhuUI.Active.EnableFocusAppearance && !SystemInformation.HighContrast)
        {
            appearance.BackColor = AppearancePolicy.FocusBackColor;
            appearance.Options.UseBackColor = true;
        }
        else if (isOurs)
        {
            appearance.BackColor = Color.Empty;
            appearance.Options.UseBackColor = false;
        }
    }
}
