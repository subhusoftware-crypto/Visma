using System.ComponentModel;
using Subhu.UI.WinForms.Infrastructure;

namespace Subhu.UI.WinForms;

/// <summary>A short status text or count.</summary>
[ToolboxItem(true)]
[Description("A short status text or count.")]
public class SubhuBadge : Label
{
    private SubhuSeverity _severity;

    /// <summary>Creates the badge.</summary>
    public SubhuBadge()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        AutoSize = true;
        ThemeSubscription.Attach(this, Invalidate);
    }

    /// <summary>The severity, which sets the color.</summary>
    [DefaultValue(SubhuSeverity.Info)]
    [Category("Appearance")]
    [Description("The severity, which sets the color.")]
    public SubhuSeverity Severity
    {
        get => _severity;
        set
        {
            _severity = value;
            Invalidate();
        }
    }

    /// <inheritdoc/>
    public override Size GetPreferredSize(Size proposedSize)
    {
        var text = TextRenderer.MeasureText(Text, Font, Size.Empty, TextFormatFlags.NoPrefix);
        var height = text.Height + LogicalToDeviceUnits(4);
        return this.Constrain(new Size(Math.Max(height, text.Width + LogicalToDeviceUnits(8)), height));
    }

    /// <inheritdoc/>
    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(Painter.Backdrop(this));
        var color = ThemeColors.ForSeverity(_severity);
        Painter.Box(e.Graphics, ClientRectangle, Height / 2, color, color, 1);
        TextRenderer.DrawText(
            e.Graphics,
            Text,
            Font,
            ClientRectangle,
            ThemeColors.OnAccent,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
    }
}
