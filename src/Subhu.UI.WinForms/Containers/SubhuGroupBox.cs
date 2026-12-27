using System.ComponentModel;
using System.Drawing.Drawing2D;
using Subhu.UI.WinForms.Infrastructure;

namespace Subhu.UI.WinForms;

/// <summary>A group of controls with a caption bar in the accent color. Without a text, there is no bar.</summary>
[ToolboxItem(true)]
[Description("A group of controls with a caption bar.")]
public class SubhuGroupBox : GroupBox
{
    /// <summary>Creates the group box.</summary>
    public SubhuGroupBox()
    {
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw,
            true);
        ThemeSubscription.Attach(this, ApplyTheme);
    }

    /// <summary>The background follows the palette, so this property cannot be changed.</summary>
    [Browsable(false)]
    [EditorBrowsable(EditorBrowsableState.Never)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public override Color BackColor
    {
        get => ThemeColors.Surface;
        set
        {
        }
    }

    /// <summary>The text color of the controls in the group. It follows the palette, so this property cannot be changed.</summary>
    [Browsable(false)]
    [EditorBrowsable(EditorBrowsableState.Never)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public override Color ForeColor
    {
        get => ThemeColors.Text;
        set
        {
        }
    }

    /// <summary>The control paints itself, so this property cannot be changed.</summary>
    [Browsable(false)]
    [EditorBrowsable(EditorBrowsableState.Never)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public new FlatStyle FlatStyle
    {
        get => base.FlatStyle;
        set
        {
        }
    }

    /// <summary>The area below the caption bar, without the padding.</summary>
    public override Rectangle DisplayRectangle
    {
        get
        {
            var top = CaptionHeight + Padding.Top;
            return new Rectangle(
                Padding.Left, top, Math.Max(0, ClientSize.Width - Padding.Horizontal), Math.Max(0, ClientSize.Height - top - Padding.Bottom));
        }
    }

    private int CaptionHeight =>
        Text.Length == 0 ? 0 : Math.Max(LogicalToDeviceUnits(SubhuTheme.Metrics.ControlHeight - 4), Font.Height + LogicalToDeviceUnits(4));

    /// <inheritdoc/>
    public override Size GetPreferredSize(Size proposedSize)
    {
        // The base class reserves one line of text for the caption, but it measures the font only in its own DisplayRectangle.
        _ = base.DisplayRectangle;
        var size = base.GetPreferredSize(proposedSize);
        return this.Constrain(size with { Height = size.Height + CaptionHeight - Font.Height });
    }

    /// <inheritdoc/>
    protected override void OnTextChanged(EventArgs e)
    {
        base.OnTextChanged(e);
        PerformLayout();
    }

    /// <inheritdoc/>
    protected override void OnPaint(PaintEventArgs e)
    {
        var graphics = e.Graphics;
        graphics.Clear(Painter.Backdrop(this));

        var radius = LogicalToDeviceUnits(SubhuTheme.Metrics.CornerRadius);
        var line = LogicalToDeviceUnits(1);
        var caption = new Rectangle(0, 0, Width, CaptionHeight);
        var bar = Enabled ? ThemeColors.Accent : ThemeColors.DisabledSurface;

        // Paint the same rounded box twice, each time only in its own part, so that all corners are round.
        PaintPart(Rectangle.FromLTRB(0, caption.Bottom, Width, Height), ThemeColors.Surface, ThemeColors.Border);
        if (caption.Height == 0)
        {
            return;
        }

        PaintPart(caption, bar, Enabled ? bar : ThemeColors.Border);

        var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;
        flags |= RightToLeft == RightToLeft.Yes ? TextFormatFlags.Right | TextFormatFlags.RightToLeft : TextFormatFlags.Left;
        if (!ShowKeyboardCues)
        {
            flags |= TextFormatFlags.HidePrefix;
        }

        var text = Rectangle.Inflate(caption, -LogicalToDeviceUnits(SubhuTheme.Metrics.HorizontalPadding), 0);
        TextRenderer.DrawText(graphics, Text, Font, text, Enabled ? ThemeColors.OnAccent : ThemeColors.DisabledText, flags);

        void PaintPart(Rectangle part, Color fill, Color border)
        {
            var state = graphics.Save();
            graphics.SetClip(part, CombineMode.Intersect);
            Painter.Box(graphics, ClientRectangle, radius, fill, border, line);
            graphics.Restore(state);
        }
    }

    private void ApplyTheme()
    {
        // Standard controls in the group take their colors from it, and must hear about a change.
        OnBackColorChanged(EventArgs.Empty);
        OnForeColorChanged(EventArgs.Empty);
        PerformLayout();
        Invalidate();
    }
}
