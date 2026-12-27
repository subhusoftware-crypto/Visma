using System.ComponentModel;
using Subhu.UI.WinForms.Infrastructure;

namespace Subhu.UI.WinForms;

/// <summary>A panel for layout. With an outline, it is a raised area with the surface color of the palette.</summary>
[ToolboxItem(true)]
[Description("A panel with an optional outline.")]
public class SubhuPanel : Panel
{
    private bool _hasOutline;

    /// <summary>Creates the panel.</summary>
    public SubhuPanel()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        ThemeSubscription.Attach(this, ApplyTheme);
    }

    /// <summary>Whether the panel has an outline and its own background. <see cref="BackColor"/> then has no effect.</summary>
    [DefaultValue(false)]
    [Category("Appearance")]
    [Description("Whether the panel has an outline and its own background.")]
    public bool HasOutline
    {
        get => _hasOutline;
        set
        {
            if (_hasOutline != value)
            {
                _hasOutline = value;
                NotifyColors();
            }
        }
    }

    /// <inheritdoc/>
    public override Color BackColor
    {
        get => _hasOutline ? ThemeColors.Surface : base.BackColor;
        set => base.BackColor = value;
    }

    /// <inheritdoc/>
    public override Color ForeColor
    {
        get => _hasOutline ? ThemeColors.Text : base.ForeColor;
        set => base.ForeColor = value;
    }

    /// <inheritdoc/>
    protected override void OnPaint(PaintEventArgs e)
    {
        if (_hasOutline)
        {
            e.Graphics.Clear(Painter.Backdrop(this));
            Painter.Box(
                e.Graphics,
                ClientRectangle,
                LogicalToDeviceUnits(SubhuTheme.Metrics.CornerRadius),
                ThemeColors.Surface,
                ThemeColors.Border,
                LogicalToDeviceUnits(1));
        }

        base.OnPaint(e);
    }

    private void ApplyTheme()
    {
        if (_hasOutline)
        {
            NotifyColors();
        }
    }

    // Standard controls in the panel take their colors from it, and must hear about a change.
    private void NotifyColors()
    {
        OnBackColorChanged(EventArgs.Empty);
        OnForeColorChanged(EventArgs.Empty);
        Invalidate();
    }
}
