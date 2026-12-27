using System.ComponentModel;
using Subhu.UI.WinForms.Infrastructure;

namespace Subhu.UI.WinForms;

/// <summary>A push button.</summary>
[ToolboxItem(true)]
[Description("A push button with a visual weight.")]
public class SubhuButton : Button
{
    private SubhuButtonKind _kind;
    private bool _hovered;
    private bool _pressed;

    /// <summary>Creates the button.</summary>
    public SubhuButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        ThemeSubscription.Attach(this, ApplyTheme);
    }

    /// <summary>The visual weight of the button.</summary>
    [DefaultValue(SubhuButtonKind.Secondary)]
    [Category("Appearance")]
    [Description("The visual weight of the button.")]
    public SubhuButtonKind Kind
    {
        get => _kind;
        set
        {
            _kind = value;
            Invalidate();
        }
    }

    /// <inheritdoc/>
    protected override Size DefaultSize => new(96, SubhuMetrics.For(SubhuDensity.Comfortable).ControlHeight);

    /// <summary>The space kept free at the end of the button.</summary>
    private protected virtual int EndWidth => 0;

    /// <summary>The text color for the current state.</summary>
    private protected Color ContentColor => !Enabled
        ? ThemeColors.DisabledText
        : Kind is SubhuButtonKind.Primary or SubhuButtonKind.Danger ? ThemeColors.OnAccent
        : Kind == SubhuButtonKind.Subtle && !SystemInformation.HighContrast ? ThemeColors.Accent
        : _hovered || _pressed ? ThemeColors.SelectedText : ThemeColors.Text;

    /// <inheritdoc/>
    public override Size GetPreferredSize(Size proposedSize)
    {
        var text = TextRenderer.MeasureText(Text, Font, Size.Empty, TextFormatFlags.SingleLine);
        var image = Image is null ? 0 : Image.Width + LogicalToDeviceUnits(6);
        return this.Constrain(new Size(
            text.Width + image + 2 * LogicalToDeviceUnits(SubhuTheme.Metrics.HorizontalPadding) + EndWidth,
            Math.Max(LogicalToDeviceUnits(SubhuTheme.Metrics.ControlHeight), text.Height + LogicalToDeviceUnits(6))));
    }

    /// <inheritdoc/>
    protected override void OnMouseEnter(EventArgs e)
    {
        _hovered = true;
        base.OnMouseEnter(e);
    }

    /// <inheritdoc/>
    protected override void OnMouseLeave(EventArgs e)
    {
        _hovered = false;
        base.OnMouseLeave(e);
    }

    /// <inheritdoc/>
    protected override void OnMouseDown(MouseEventArgs e)
    {
        _pressed = e.Button == MouseButtons.Left;
        base.OnMouseDown(e);
    }

    /// <inheritdoc/>
    protected override void OnMouseUp(MouseEventArgs e)
    {
        _pressed = false;
        base.OnMouseUp(e);
    }

    /// <inheritdoc/>
    protected override void OnPaint(PaintEventArgs e)
    {
        var graphics = e.Graphics;
        graphics.Clear(Painter.Backdrop(this));

        var (fill, border) = GetColors();
        var radius = LogicalToDeviceUnits(SubhuTheme.Metrics.CornerRadius);
        Painter.Box(graphics, ClientRectangle, radius, fill, border, LogicalToDeviceUnits(1));

        var padding = LogicalToDeviceUnits(4);
        var content = new Rectangle(padding, 0, Math.Max(0, Width - 2 * padding - EndWidth), Height);
        if (RightToLeft == RightToLeft.Yes)
        {
            content.X += EndWidth;
        }

        if (Image is not null)
        {
            var gap = LogicalToDeviceUnits(6);
            var textWidth = TextRenderer.MeasureText(graphics, Text, Font).Width;
            var total = Image.Width + (Text.Length > 0 ? gap + textWidth : 0);
            var x = content.X + Math.Max(0, (content.Width - total) / 2);
            var y = (Height - Image.Height) / 2;
            if (Enabled)
            {
                graphics.DrawImage(Image, x, y, Image.Width, Image.Height);
            }
            else
            {
                ControlPaint.DrawImageDisabled(graphics, Image, x, y, fill);
            }

            content = Rectangle.FromLTRB(x + Image.Width + gap, 0, content.Right, Height);
        }

        var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;
        flags |= Image is null ? TextFormatFlags.HorizontalCenter : TextFormatFlags.Left;
        if (!UseMnemonic)
        {
            flags |= TextFormatFlags.NoPrefix;
        }
        else if (!ShowKeyboardCues)
        {
            flags |= TextFormatFlags.HidePrefix;
        }

        TextRenderer.DrawText(graphics, Text, Font, content, ContentColor, flags);
        PaintEnd(graphics);

        if (Focused && ShowFocusCues)
        {
            var ring = Rectangle.Inflate(ClientRectangle, -LogicalToDeviceUnits(3), -LogicalToDeviceUnits(3));
            Painter.Box(graphics, ring, radius, Color.Transparent, ContentColor, LogicalToDeviceUnits(1));
        }
    }

    /// <summary>Paints the space reserved by <see cref="EndWidth"/>.</summary>
    private protected virtual void PaintEnd(Graphics graphics)
    {
    }

    private void ApplyTheme()
    {
        if (AutoSize)
        {
            PerformLayout();
            Parent?.PerformLayout(this, nameof(PreferredSize));
        }

        Invalidate();
    }

    private (Color Fill, Color Border) GetColors()
    {
        if (!Enabled)
        {
            return Kind == SubhuButtonKind.Subtle
                ? (Color.Transparent, Color.Transparent)
                : (ThemeColors.DisabledSurface, ThemeColors.Border);
        }

        var active = _hovered || _pressed;
        switch (Kind)
        {
            case SubhuButtonKind.Primary:
                var accent = active ? ThemeColors.AccentHover : ThemeColors.Accent;
                return (accent, accent);
            case SubhuButtonKind.Danger:
                var error = active ? ControlPaint.Dark(ThemeColors.Error, 0.02f) : ThemeColors.Error;
                return (error, error);
            case SubhuButtonKind.Subtle:
                return (active ? ThemeColors.AccentSubtle : Color.Transparent, Color.Transparent);
            default:
                return (active ? ThemeColors.AccentSubtle : ThemeColors.Surface, ThemeColors.BorderStrong);
        }
    }
}
