using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using Subhu.UI.WinForms.Infrastructure;

namespace Subhu.UI.WinForms;

/// <summary>A password editor. The eye button or Alt+F8 shows and hides the password.</summary>
[ToolboxItem(true)]
[Description("A password editor with a button that shows and hides the password.")]
public class SubhuPasswordBox : SubhuTextBoxBase
{
    // UseSystemPasswordChar is not used, because changing it recreates the window and loses the position of the caret.
    private const char MaskCharacter = '\u25CF';

    /// <summary>Creates the editor.</summary>
    public SubhuPasswordBox() => Inner.PasswordChar = MaskCharacter;

    /// <summary>The password. The designer does not show or save it.</summary>
    [AllowNull]
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public override string Text
    {
        get => base.Text;
        set => base.Text = value;
    }

    /// <summary>The largest number of characters the user can type.</summary>
    [DefaultValue(32767)]
    [Category("Behavior")]
    [Description("The largest number of characters the user can type.")]
    public int MaxLength
    {
        get => Inner.MaxLength;
        set => Inner.MaxLength = value;
    }

    /// <summary>Whether the password is readable.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool PasswordVisible
    {
        get => Inner.PasswordChar == '\0';
        set
        {
            if (PasswordVisible != value)
            {
                Inner.PasswordChar = value ? '\0' : MaskCharacter;
                Invalidate();
                Inner.Announce(SubhuText.Get(value ? SubhuTextKey.PasswordShown : SubhuTextKey.PasswordHidden));
            }
        }
    }

    private protected override int ButtonCount => 1;

    /// <inheritdoc/>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyData == (Keys.Alt | Keys.F8) && !ReadOnly)
        {
            PasswordVisible = !PasswordVisible;
            e.SuppressKeyPress = true;
            return;
        }

        base.OnKeyDown(e);
    }

    private protected override void PaintButton(Graphics graphics, int index, Rectangle area, Color color) =>
        Painter.Eye(graphics, area, color, isCrossed: PasswordVisible, this.Scale());

    private protected override void OnButtonClick(int index) => PasswordVisible = !PasswordVisible;
}
