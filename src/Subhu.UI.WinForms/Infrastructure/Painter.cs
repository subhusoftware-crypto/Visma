using System.Drawing.Drawing2D;

namespace Subhu.UI.WinForms.Infrastructure;

internal static class Painter
{
    /// <summary>The first opaque background behind a control, used for the area outside rounded corners.</summary>
    public static Color Backdrop(Control control)
    {
        for (var parent = control.Parent; parent is not null; parent = parent.Parent)
        {
            if (parent.BackColor.A == byte.MaxValue)
            {
                return parent.BackColor;
            }
        }

        return SystemColors.Control;
    }

    public static void Box(Graphics graphics, Rectangle bounds, int radius, Color fill, Color border, int borderWidth)
    {
        if (bounds.Width <= borderWidth || bounds.Height <= borderWidth)
        {
            return;
        }

        var previous = graphics.SmoothingMode;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;

        // GDI+ centers a pen on its path, so the path moves inwards by half the line to stay in the bounds.
        var inset = Math.Max(borderWidth, 1) / 2f;
        var area = new RectangleF(bounds.X + inset, bounds.Y + inset, bounds.Width - 2 * inset, bounds.Height - 2 * inset);
        using (var path = RoundedPath(area, radius))
        {
            using var brush = new SolidBrush(fill);
            graphics.FillPath(brush, path);
            if (borderWidth > 0)
            {
                using var pen = new Pen(border, borderWidth);
                graphics.DrawPath(pen, path);
            }
        }

        graphics.SmoothingMode = previous;
    }

    public static void Chevron(Graphics graphics, Rectangle area, Color color, bool up, float scale)
    {
        var half = 4f * scale;
        var rise = (up ? -2f : 2f) * scale;
        var center = new PointF(area.X + area.Width / 2f, area.Y + area.Height / 2f);
        Lines(graphics, color, 1.5f * scale,
            new PointF(center.X - half, center.Y - rise),
            new PointF(center.X, center.Y + rise),
            new PointF(center.X + half, center.Y - rise));
    }

    public static void Check(Graphics graphics, Rectangle box, Color color, float scale) =>
        Lines(graphics, color, 2f * scale,
            new PointF(box.X + box.Width * 0.24f, box.Y + box.Height * 0.52f),
            new PointF(box.X + box.Width * 0.43f, box.Y + box.Height * 0.70f),
            new PointF(box.X + box.Width * 0.76f, box.Y + box.Height * 0.32f));

    public static void Cross(Graphics graphics, Rectangle area, Color color, float scale)
    {
        var half = 4f * scale;
        var x = area.X + area.Width / 2f;
        var y = area.Y + area.Height / 2f;
        Lines(graphics, color, 1.5f * scale, new PointF(x - half, y - half), new PointF(x + half, y + half));
        Lines(graphics, color, 1.5f * scale, new PointF(x + half, y - half), new PointF(x - half, y + half));
    }

    public static void Calendar(Graphics graphics, Rectangle area, Color color, float scale)
    {
        var width = 13f * scale;
        var height = 12f * scale;
        var left = area.X + (area.Width - width) / 2f;
        var top = area.Y + (area.Height - height) / 2f;
        using var pen = new Pen(color, 1.25f * scale);
        graphics.DrawRectangle(pen, left, top, width, height);
        graphics.DrawLine(pen, left, top + 4f * scale, left + width, top + 4f * scale);
    }

    public static void Magnifier(Graphics graphics, Rectangle area, Color color, float scale)
    {
        var size = 8f * scale;
        var x = area.X + (area.Width - size) / 2f - 1.5f * scale;
        var y = area.Y + (area.Height - size) / 2f - 1.5f * scale;
        var previous = graphics.SmoothingMode;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using (var pen = new Pen(color, 1.5f * scale))
        {
            graphics.DrawEllipse(pen, x, y, size, size);
        }

        graphics.SmoothingMode = previous;
        var edge = size * 0.87f;
        Lines(graphics, color, 1.5f * scale, new PointF(x + edge, y + edge), new PointF(x + edge + 4f * scale, y + edge + 4f * scale));
    }

    public static void Eye(Graphics graphics, Rectangle area, Color color, bool isCrossed, float scale)
    {
        var half = 7f * scale;
        var rise = 6f * scale;
        var x = area.X + area.Width / 2f;
        var y = area.Y + area.Height / 2f;
        var previous = graphics.SmoothingMode;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using (var pen = new Pen(color, 1.25f * scale) { LineJoin = LineJoin.Round })
        using (var lids = new GraphicsPath())
        {
            lids.AddBezier(x - half, y, x - half / 2, y - rise, x + half / 2, y - rise, x + half, y);
            lids.AddBezier(x + half, y, x + half / 2, y + rise, x - half / 2, y + rise, x - half, y);
            graphics.DrawPath(pen, lids);
        }

        using (var brush = new SolidBrush(color))
        {
            graphics.FillEllipse(brush, x - 2f * scale, y - 2f * scale, 4f * scale, 4f * scale);
        }

        graphics.SmoothingMode = previous;
        if (isCrossed)
        {
            Lines(graphics, color, 1.25f * scale, new PointF(x - 5f * scale, y + 5f * scale), new PointF(x + 5f * scale, y - 5f * scale));
        }
    }

    /// <summary>Draws a filled severity symbol. The shape differs per severity so color is not the only cue.</summary>
    public static void SeverityGlyph(Graphics graphics, Rectangle box, SubhuSeverity severity, Color fill, Color symbol, float scale)
    {
        var previous = graphics.SmoothingMode;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var brush = new SolidBrush(fill);
        using var mark = new SolidBrush(symbol);
        var x = box.X + box.Width / 2f;

        if (severity == SubhuSeverity.Warning)
        {
            graphics.FillPolygon(brush, [new PointF(x, box.Top), new PointF(box.Right, box.Bottom), new PointF(box.Left, box.Bottom)]);
        }
        else
        {
            graphics.FillEllipse(brush, box);
        }

        switch (severity)
        {
            case SubhuSeverity.Success:
                Check(graphics, box, symbol, scale * 0.8f);
                break;
            case SubhuSeverity.Info:
                Dot(box.Height * 0.28f);
                Bar(box.Height * 0.44f, box.Height * 0.34f);
                break;
            default:
                var top = severity == SubhuSeverity.Warning ? 0.36f : 0.22f;
                Bar(box.Height * top, box.Height * 0.32f);
                Dot(box.Height * 0.80f);
                break;
        }

        graphics.SmoothingMode = previous;

        void Bar(float offset, float height) => graphics.FillRectangle(mark, x - 0.9f * scale, box.Y + offset, 1.8f * scale, height);
        void Dot(float offset) => graphics.FillEllipse(mark, x - 1.1f * scale, box.Y + offset - 1.1f * scale, 2.2f * scale, 2.2f * scale);
    }

    private static void Lines(Graphics graphics, Color color, float width, params PointF[] points)
    {
        var previous = graphics.SmoothingMode;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var pen = new Pen(color, width) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        graphics.DrawLines(pen, points);
        graphics.SmoothingMode = previous;
    }

    private static GraphicsPath RoundedPath(RectangleF area, float radius)
    {
        var path = new GraphicsPath();
        var diameter = Math.Min(radius * 2, Math.Min(area.Width, area.Height));
        if (diameter < 1)
        {
            path.AddRectangle(area);
            return path;
        }

        path.AddArc(area.Left, area.Top, diameter, diameter, 180, 90);
        path.AddArc(area.Right - diameter, area.Top, diameter, diameter, 270, 90);
        path.AddArc(area.Right - diameter, area.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(area.Left, area.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }
}
