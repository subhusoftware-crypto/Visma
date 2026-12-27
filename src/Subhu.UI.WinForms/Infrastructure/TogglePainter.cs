namespace Subhu.UI.WinForms.Infrastructure;

/// <summary>The layout shared by check boxes, switches and radio buttons: a glyph followed by text.</summary>
internal static class TogglePainter
{
    private const int GlyphHeight = 16;
    private const int Gap = 8;

    public static Size Measure(ButtonBase control, int glyphWidth)
    {
        var text = TextRenderer.MeasureText(control.Text, control.Font);
        var width = control.LogicalToDeviceUnits(glyphWidth + 4);
        if (control.Text.Length > 0)
        {
            width += control.LogicalToDeviceUnits(Gap) + text.Width;
        }

        return new Size(width, Math.Max(control.LogicalToDeviceUnits(24), text.Height + control.LogicalToDeviceUnits(4)));
    }

    /// <summary>Paints the background, text and focus indicator, and returns the area for the glyph.</summary>
    public static Rectangle PaintText(
        ButtonBase control, Graphics graphics, int glyphWidth, bool focused, bool useMnemonic, bool showMnemonic)
    {
        graphics.Clear(Painter.Backdrop(control));

        var rightToLeft = control.RightToLeft == RightToLeft.Yes;
        var size = new Size(control.LogicalToDeviceUnits(glyphWidth), control.LogicalToDeviceUnits(GlyphHeight));
        var inset = control.LogicalToDeviceUnits(2);
        var glyph = new Rectangle(
            rightToLeft ? control.Width - inset - size.Width : inset, (control.Height - size.Height) / 2, size.Width, size.Height);

        var gap = control.LogicalToDeviceUnits(Gap);
        var text = rightToLeft
            ? Rectangle.FromLTRB(0, 0, glyph.Left - gap, control.Height)
            : Rectangle.FromLTRB(glyph.Right + gap, 0, control.Width, control.Height);

        var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis;
        flags |= rightToLeft ? TextFormatFlags.Right | TextFormatFlags.RightToLeft : TextFormatFlags.Left;
        if (!useMnemonic)
        {
            flags |= TextFormatFlags.NoPrefix;
        }
        else if (!showMnemonic)
        {
            flags |= TextFormatFlags.HidePrefix;
        }

        TextRenderer.DrawText(
            graphics, control.Text, control.Font, text, control.Enabled ? ThemeColors.Text : ThemeColors.DisabledText, flags);

        if (focused)
        {
            Painter.Box(
                graphics,
                control.ClientRectangle,
                control.LogicalToDeviceUnits(3),
                Color.Transparent,
                ThemeColors.Accent,
                control.LogicalToDeviceUnits(1));
        }

        return glyph;
    }

    public static (Color Fill, Color Border, Color Mark) GetColors(bool enabled, bool filled) => (enabled, filled) switch
    {
        (false, true) => (ThemeColors.DisabledText, ThemeColors.DisabledText, ThemeColors.DisabledSurface),
        (false, false) => (ThemeColors.DisabledSurface, ThemeColors.DisabledText, ThemeColors.DisabledText),
        (true, true) => (ThemeColors.Accent, ThemeColors.Accent, ThemeColors.OnAccent),
        _ => (ThemeColors.Surface, ThemeColors.BorderStrong, ThemeColors.Text),
    };

    public static void Refresh(Control control)
    {
        if (control.AutoSize)
        {
            control.Size = control.GetPreferredSize(Size.Empty);
        }

        control.Invalidate();
    }
}
