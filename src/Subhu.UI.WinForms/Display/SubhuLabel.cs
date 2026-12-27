using System.ComponentModel;
using Subhu.UI.WinForms.Infrastructure;

namespace Subhu.UI.WinForms;

/// <summary>
/// A caption for an editor. Place it directly before the editor in the tab order: screen readers then use it as
/// the editor's name, and its access key moves focus to the editor.
/// </summary>
[ToolboxItem(true)]
[Description("A caption for an editor.")]
public class SubhuLabel : Label
{
    private bool _isRequired;
    private bool _isMuted;

    /// <summary>Creates the label.</summary>
    public SubhuLabel()
    {
        AutoSize = true;
        ThemeSubscription.Attach(this, () =>
        {
            ForeColor = _isMuted ? ThemeColors.TextMuted : ThemeColors.Text;
            Invalidate();
        });
    }

    /// <summary>Whether the caption marks a required field with an asterisk.</summary>
    [DefaultValue(false)]
    [Category("Appearance")]
    [Description("Whether the caption marks a required field with an asterisk.")]
    public bool IsRequired
    {
        get => _isRequired;
        set
        {
            _isRequired = value;
            AccessibleDescription = value ? SubhuText.Get(SubhuTextKey.Required) : null;
            Parent?.PerformLayout(this, nameof(PreferredSize));
            Size = AutoSize ? GetPreferredSize(Size.Empty) : Size;
            Invalidate();
        }
    }

    /// <summary>Whether the text uses the quieter color for help text.</summary>
    [DefaultValue(false)]
    [Category("Appearance")]
    [Description("Whether the text uses the quieter color for help text.")]
    public bool IsMuted
    {
        get => _isMuted;
        set
        {
            _isMuted = value;
            ForeColor = value ? ThemeColors.TextMuted : ThemeColors.Text;
        }
    }

    /// <summary>The color follows the palette, so the designer does not save it.</summary>
    [Browsable(false)]
    [EditorBrowsable(EditorBrowsableState.Never)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public override Color ForeColor
    {
        get => base.ForeColor;
        set => base.ForeColor = value;
    }

    /// <inheritdoc/>
    public override Size GetPreferredSize(Size proposedSize)
    {
        var size = base.GetPreferredSize(proposedSize);
        return _isRequired ? this.Constrain(size with { Width = size.Width + MarkWidth }) : size;
    }

    private int MarkWidth => LogicalToDeviceUnits(10);

    /// <inheritdoc/>
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (_isRequired)
        {
            var x = RightToLeft == RightToLeft.Yes ? 0 : Width - MarkWidth;
            TextRenderer.DrawText(
                e.Graphics, "*", Font, new Rectangle(x, 0, MarkWidth, Height), ThemeColors.Error, TextFormatFlags.NoPadding);
        }
    }
}
