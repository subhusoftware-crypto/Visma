using System.ComponentModel;
using Subhu.UI.WinForms.Infrastructure;

namespace Subhu.UI.WinForms;

/// <summary>Adds a themed tooltip to other controls. Do not put information that is needed only in a tooltip.</summary>
[ToolboxItem(true)]
[Description("Adds a themed tooltip to other controls.")]
public class SubhuToolTip : ToolTip
{
    private const TextFormatFlags Flags = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix;

    /// <summary>Creates the component.</summary>
    public SubhuToolTip() => Initialize();

    /// <summary>Creates the component inside a container.</summary>
    /// <param name="container">The container that disposes the component.</param>
    public SubhuToolTip(IContainer container)
        : base(container) => Initialize();

    private void Initialize()
    {
        OwnerDraw = true;
        Popup += OnPopup;
        Draw += OnDraw;
    }

    private void OnPopup(object? sender, PopupEventArgs e)
    {
        if (e.AssociatedControl is not { } control)
        {
            return;
        }

        var limit = new Size(control.LogicalToDeviceUnits(320), int.MaxValue);
        var text = TextRenderer.MeasureText(GetToolTip(control), control.Font, limit, Flags);
        e.ToolTipSize = new Size(text.Width + control.LogicalToDeviceUnits(16), text.Height + control.LogicalToDeviceUnits(10));
    }

    private static void OnDraw(object? sender, DrawToolTipEventArgs e)
    {
        var control = e.AssociatedControl;
        using var fill = new SolidBrush(ThemeColors.Surface);
        using var border = new Pen(ThemeColors.BorderStrong);
        e.Graphics.FillRectangle(fill, e.Bounds);
        e.Graphics.DrawRectangle(border, 0, 0, e.Bounds.Width - 1, e.Bounds.Height - 1);

        var area = Rectangle.Inflate(e.Bounds, -(control?.LogicalToDeviceUnits(8) ?? 8), -(control?.LogicalToDeviceUnits(5) ?? 5));
        TextRenderer.DrawText(e.Graphics, e.ToolTipText, control?.Font ?? e.Font, area, ThemeColors.Text, Flags);
    }
}
