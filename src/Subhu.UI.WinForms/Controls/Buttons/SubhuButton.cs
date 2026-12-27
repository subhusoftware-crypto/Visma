using System.ComponentModel;
using DevExpress.LookAndFeel;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;

namespace Subhu.UI.WinForms.Controls;

/// <summary>A command button. Set <c>AutoSize</c> when the caption can be translated.</summary>
[ToolboxItem(true)]
[Description("A command button.")]
public class SubhuButton : SimpleButton
{
    private SubhuButtonKind _kind;

    /// <summary>The visual weight of the button. The colors come from the skin.</summary>
    [Category("Subhu UI")]
    [DefaultValue(SubhuButtonKind.Secondary)]
    [Description("The visual weight of the button.")]
    public SubhuButtonKind Kind
    {
        get => _kind;
        set
        {
            if (_kind == value)
            {
                return;
            }

            _kind = value;
            PaintStyle = value == SubhuButtonKind.Subtle ? PaintStyles.Light : PaintStyles.Default;

            // These are not fixed colors: DevExpress replaces them with colors of the active skin.
            var fill = value switch
            {
                SubhuButtonKind.Primary => DXSkinColors.FillColors.Primary,
                SubhuButtonKind.Danger => DXSkinColors.FillColors.Danger,
                _ => Color.Empty,
            };
            Appearance.BackColor = fill;
            Appearance.Options.UseBackColor = !fill.IsEmpty;
        }
    }

    /// <inheritdoc/>
    protected override Size DefaultSize => new(100, SubhuMetrics.For(SubhuDensity.Comfortable).ControlHeight);
}
