namespace Subhu.UI.WinForms.Infrastructure;

/// <summary>Paints the rows of list boxes and combo boxes.</summary>
internal static class ItemPainter
{
    public static int RowHeight(Control control) => Math.Clamp(
        Math.Max(control.LogicalToDeviceUnits(SubhuTheme.Metrics.ControlHeight - 6), control.Font.Height + control.LogicalToDeviceUnits(4)),
        1,
        byte.MaxValue); // The native controls store the row height in one byte.

    public static void Paint(Control control, DrawItemEventArgs e, string? text)
    {
        var selected = (e.State & DrawItemState.Selected) != 0;
        var fill = !control.Enabled ? ThemeColors.DisabledSurface : selected ? ThemeColors.AccentSubtle : ThemeColors.Surface;
        using (var brush = new SolidBrush(fill))
        {
            e.Graphics.FillRectangle(brush, e.Bounds);
        }

        if (selected && control.Enabled)
        {
            // A bar marks the selection for users who cannot see the difference between the two backgrounds.
            using var accent = new SolidBrush(ThemeColors.Accent);
            var width = control.LogicalToDeviceUnits(3);
            var x = control.RightToLeft == RightToLeft.Yes ? e.Bounds.Right - width : e.Bounds.X;
            e.Graphics.FillRectangle(accent, x, e.Bounds.Y, width, e.Bounds.Height);
        }

        PaintText(control, e.Graphics, e.Bounds, text, selected);

        if ((e.State & DrawItemState.Focus) != 0 && (e.State & DrawItemState.NoFocusRect) == 0)
        {
            ControlPaint.DrawFocusRectangle(e.Graphics, e.Bounds, ThemeColors.Text, fill);
        }
    }

    public static void PaintText(Control control, Graphics graphics, Rectangle bounds, string? text, bool selected)
    {
        var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
        flags |= control.RightToLeft == RightToLeft.Yes ? TextFormatFlags.Right | TextFormatFlags.RightToLeft : TextFormatFlags.Left;
        var padding = control.LogicalToDeviceUnits(6);
        var color = !control.Enabled ? ThemeColors.DisabledText : selected ? ThemeColors.SelectedText : ThemeColors.Text;
        TextRenderer.DrawText(graphics, text, control.Font, Rectangle.Inflate(bounds, -padding, 0), color, flags);
    }
}
