using System.ComponentModel;
using Subhu.UI.WinForms.Infrastructure;

namespace Subhu.UI.WinForms;

/// <summary>
/// A button with a main action and a menu of related actions. Down, F4 or Alt+Down opens the menu.
/// </summary>
[ToolboxItem(true)]
[Description("A button with a main action and a menu of related actions.")]
public class SubhuSplitButton : SubhuButton
{
    /// <summary>The menu with the related actions.</summary>
    [DefaultValue(null)]
    [Category("Behavior")]
    [Description("The menu with the related actions.")]
    public ContextMenuStrip? DropDownMenu { get; set; }

    private protected override int EndWidth => LogicalToDeviceUnits(24);

    private Rectangle DropDownArea => RightToLeft == RightToLeft.Yes
        ? new Rectangle(0, 0, EndWidth, Height)
        : new Rectangle(Width - EndWidth, 0, EndWidth, Height);

    /// <summary>Opens the menu.</summary>
    public void OpenMenu()
    {
        if (DropDownMenu is { Items.Count: > 0 } menu)
        {
            menu.Show(this, new Point(0, Height));
            menu.Items[0].Select();
        }
    }

    /// <inheritdoc/>
    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left && DropDownArea.Contains(e.Location))
        {
            // Not passed to the base class, which would raise Click for the main action.
            Focus();
            OpenMenu();
            return;
        }

        base.OnMouseDown(e);
    }

    /// <inheritdoc/>
    protected override bool IsInputKey(Keys keyData) =>
        keyData is Keys.Down or (Keys.Alt | Keys.Down) || base.IsInputKey(keyData);

    /// <inheritdoc/>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyData is Keys.Down or Keys.F4 or (Keys.Alt | Keys.Down))
        {
            OpenMenu();
            e.Handled = true;
            return;
        }

        base.OnKeyDown(e);
    }

    private protected override void PaintEnd(Graphics graphics)
    {
        var area = DropDownArea;
        var inset = LogicalToDeviceUnits(6);
        using var pen = new Pen(ContentColor, LogicalToDeviceUnits(1));
        var x = RightToLeft == RightToLeft.Yes ? area.Right : area.Left;
        graphics.DrawLine(pen, x, inset, x, Height - inset);
        Painter.Chevron(graphics, area, ContentColor, up: false, this.Scale());
    }
}
