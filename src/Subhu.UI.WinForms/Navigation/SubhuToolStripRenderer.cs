using Subhu.UI.WinForms.Infrastructure;

namespace Subhu.UI.WinForms;

/// <summary>
/// Paints menus, toolbars and status bars with the active palette. <see cref="SubhuUI.Initialize"/> uses it for the whole
/// application.
/// </summary>
public class SubhuToolStripRenderer : ToolStripProfessionalRenderer
{
    /// <summary>Creates the renderer.</summary>
    public SubhuToolStripRenderer()
        : base(new Colors()) => RoundedEdges = false;

    /// <inheritdoc/>
    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        e.TextColor = TextColor(e.Item);
        base.OnRenderItemText(e);
    }

    /// <inheritdoc/>
    protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        e.ArrowColor = e.Item is null ? ThemeColors.Text : TextColor(e.Item);
        base.OnRenderArrow(e);
    }

    /// <inheritdoc/>
    protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        var box = Rectangle.Inflate(e.ImageRectangle, 1, 1);
        Painter.Box(e.Graphics, box, 3, ThemeColors.Accent, ThemeColors.Accent, 1);

        // The standard check mark is a black picture, which cannot be seen with a dark palette.
        if (e.Item is ToolStripMenuItem { Image: null })
        {
            Painter.Check(e.Graphics, box, ThemeColors.OnAccent, (e.ToolStrip?.DeviceDpi ?? 96) / 96f);
        }
        else
        {
            base.OnRenderItemImage(e);
        }
    }

    private static Color TextColor(ToolStripItem item) => !item.Enabled ? ThemeColors.DisabledText
        : item.Selected || item.Pressed ? ThemeColors.SelectedText : ThemeColors.Text;

    private sealed class Colors : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground => ThemeColors.Surface;
        public override Color MenuBorder => ThemeColors.BorderStrong;
        public override Color MenuItemBorder => ThemeColors.AccentSubtle;
        public override Color MenuItemSelected => ThemeColors.AccentSubtle;
        public override Color MenuItemSelectedGradientBegin => ThemeColors.AccentSubtle;
        public override Color MenuItemSelectedGradientEnd => ThemeColors.AccentSubtle;
        public override Color MenuItemPressedGradientBegin => ThemeColors.AccentSubtle;
        public override Color MenuItemPressedGradientMiddle => ThemeColors.AccentSubtle;
        public override Color MenuItemPressedGradientEnd => ThemeColors.AccentSubtle;
        public override Color MenuStripGradientBegin => ThemeColors.Background;
        public override Color MenuStripGradientEnd => ThemeColors.Background;
        public override Color ImageMarginGradientBegin => ThemeColors.Surface;
        public override Color ImageMarginGradientMiddle => ThemeColors.Surface;
        public override Color ImageMarginGradientEnd => ThemeColors.Surface;
        public override Color SeparatorDark => ThemeColors.Border;
        public override Color SeparatorLight => ThemeColors.Surface;
        public override Color ToolStripGradientBegin => ThemeColors.Background;
        public override Color ToolStripGradientMiddle => ThemeColors.Background;
        public override Color ToolStripGradientEnd => ThemeColors.Background;
        public override Color ToolStripBorder => ThemeColors.Border;
        public override Color ToolStripContentPanelGradientBegin => ThemeColors.Background;
        public override Color ToolStripContentPanelGradientEnd => ThemeColors.Background;
        public override Color ToolStripPanelGradientBegin => ThemeColors.Background;
        public override Color ToolStripPanelGradientEnd => ThemeColors.Background;
        public override Color OverflowButtonGradientBegin => ThemeColors.Background;
        public override Color OverflowButtonGradientMiddle => ThemeColors.Background;
        public override Color OverflowButtonGradientEnd => ThemeColors.Background;
        public override Color StatusStripGradientBegin => ThemeColors.Background;
        public override Color StatusStripGradientEnd => ThemeColors.Background;
        public override Color GripDark => ThemeColors.BorderStrong;
        public override Color GripLight => ThemeColors.Background;
        public override Color ButtonSelectedBorder => ThemeColors.AccentSubtle;
        public override Color ButtonSelectedGradientBegin => ThemeColors.AccentSubtle;
        public override Color ButtonSelectedGradientMiddle => ThemeColors.AccentSubtle;
        public override Color ButtonSelectedGradientEnd => ThemeColors.AccentSubtle;
        public override Color ButtonPressedBorder => ThemeColors.Accent;
        public override Color ButtonPressedGradientBegin => ThemeColors.AccentSubtle;
        public override Color ButtonPressedGradientMiddle => ThemeColors.AccentSubtle;
        public override Color ButtonPressedGradientEnd => ThemeColors.AccentSubtle;
        public override Color ButtonCheckedGradientBegin => ThemeColors.AccentSubtle;
        public override Color ButtonCheckedGradientMiddle => ThemeColors.AccentSubtle;
        public override Color ButtonCheckedGradientEnd => ThemeColors.AccentSubtle;
    }
}
