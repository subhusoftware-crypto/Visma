namespace Subhu.UI.WinForms.Infrastructure;

internal sealed class SeverityIcon : Control
{
    private readonly SubhuSeverity _severity;

    public SeverityIcon(SubhuSeverity severity)
    {
        _severity = severity;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        SetStyle(ControlStyles.Selectable, false);
        AccessibleRole = AccessibleRole.Graphic;
        AccessibleName = SubhuText.ForSeverity(severity);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(Painter.Backdrop(this));
        var area = Rectangle.Inflate(ClientRectangle, -1, -1);
        Painter.SeverityGlyph(
            e.Graphics, area, _severity, ThemeColors.ForSeverity(_severity), ThemeColors.OnAccent, area.Height / 14f);
    }
}
