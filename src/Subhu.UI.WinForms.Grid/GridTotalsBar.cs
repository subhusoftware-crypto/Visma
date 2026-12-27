using System.ComponentModel;
using Subhu.UI.WinForms.Infrastructure;

namespace Subhu.UI.WinForms;

/// <summary>The line with totals below the rows. Its values are placed under their columns.</summary>
[ToolboxItem(false)]
internal sealed class GridTotalsBar : Control
{
    private readonly SubhuDataGrid _grid;
    private readonly GridView _view;

    public GridTotalsBar(SubhuDataGrid grid, GridView view)
    {
        (_grid, _view) = (grid, view);
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw,
            true);
        SetStyle(ControlStyles.Selectable, false);
        Dock = DockStyle.Bottom;
        AccessibleRole = AccessibleRole.StaticText;
    }

    protected override AccessibleObject CreateAccessibilityInstance() => new TotalsAccessibleObject(this);

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(ThemeColors.Background);
        using (var brush = new SolidBrush(ThemeColors.Accent))
        {
            e.Graphics.FillRectangle(brush, 0, 0, Width, LogicalToDeviceUnits(2));
        }

        foreach (var column in _grid.Columns)
        {
            if (column is { IsVisible: true, Native: { } native } && _grid.GetTotalText(column) is { Length: > 0 } text)
            {
                var area = _view.GetColumnDisplayRectangle(native.Index, cutOverflow: false);
                if (area.Width > 0)
                {
                    ItemPainter.PaintText(
                        this, e.Graphics, new Rectangle(area.X, LogicalToDeviceUnits(2), area.Width, Height - LogicalToDeviceUnits(2)), text,
                        ThemeColors.Text, column.Alignment);
                }
            }
        }

        base.OnPaint(e);
    }

    private sealed class TotalsAccessibleObject(GridTotalsBar bar) : ControlAccessibleObject(bar)
    {
        public override string Name => SubhuText.Get(SubhuTextKey.Totals) + ": " + string.Join(", ", bar._grid.Columns
            .Select(column => (column.Title, Text: bar._grid.GetTotalText(column)))
            .Where(total => total.Text.Length > 0).Select(total => $"{total.Title} {total.Text}"));
    }
}
