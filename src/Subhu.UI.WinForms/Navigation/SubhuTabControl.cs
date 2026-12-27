using System.ComponentModel;
using Subhu.UI.WinForms.Infrastructure;

namespace Subhu.UI.WinForms;

/// <summary>Pages with tabs at the top. Ctrl+Tab and Ctrl+Shift+Tab change the page, and so do the arrow keys on a tab.</summary>
[ToolboxItem(true)]
[Description("Pages with tabs at the top.")]
public class SubhuTabControl : TabControl
{
    private int _hovered = -1;
    private FontHandle? _fontHandle;

    /// <summary>Creates the control.</summary>
    public SubhuTabControl()
    {
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw,
            true);
        ThemeSubscription.Attach(this, ApplyTheme);
    }

    /// <summary>The tabs are always at the top, so this property cannot be changed.</summary>
    [Browsable(false)]
    [EditorBrowsable(EditorBrowsableState.Never)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public new TabAlignment Alignment
    {
        get => base.Alignment;
        set
        {
        }
    }

    /// <summary>The control paints itself, so this property cannot be changed.</summary>
    [Browsable(false)]
    [EditorBrowsable(EditorBrowsableState.Never)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public new TabAppearance Appearance
    {
        get => base.Appearance;
        set
        {
        }
    }

    /// <summary>The control paints itself, so this property cannot be changed.</summary>
    [Browsable(false)]
    [EditorBrowsable(EditorBrowsableState.Never)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public new TabDrawMode DrawMode
    {
        get => base.DrawMode;
        set
        {
        }
    }

    /// <summary>The space around the text of a tab follows the density.</summary>
    [Browsable(false)]
    [EditorBrowsable(EditorBrowsableState.Never)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public new Point Padding
    {
        get => base.Padding;
        set
        {
        }
    }

    /// <inheritdoc/>
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ApplyFont();

        // Code of the designer can set the colors of a page after it was added.
        ApplyPageColors();
    }

    /// <inheritdoc/>
    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        ApplyFont();
    }

    /// <inheritdoc/>
    protected override void OnControlAdded(ControlEventArgs e)
    {
        base.OnControlAdded(e);
        ApplyPageColors();
    }

    /// <inheritdoc/>
    protected override bool ProcessDialogKey(Keys keyData) => EnterNavigation.TryMove(this, keyData) || base.ProcessDialogKey(keyData);

    /// <inheritdoc/>
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        SetHovered(Enumerable.Range(0, TabCount).FirstOrDefault(index => GetTabRect(index).Contains(e.Location), -1));
    }

    /// <inheritdoc/>
    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        SetHovered(-1);
    }

    /// <inheritdoc/>
    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        Invalidate();
    }

    /// <inheritdoc/>
    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        Invalidate();
    }

    /// <inheritdoc/>
    protected override void OnPaint(PaintEventArgs e)
    {
        var graphics = e.Graphics;
        graphics.Clear(Painter.Backdrop(this));

        var line = LogicalToDeviceUnits(1);
        var top = TabCount > 0 ? GetTabRect(0).Bottom : 0;
        for (var index = 1; index < TabCount; index++)
        {
            top = Math.Max(top, GetTabRect(index).Bottom);
        }

        var body = Rectangle.FromLTRB(0, Math.Min(top, Height), Width, Height);
        Painter.Box(graphics, body, 0, ThemeColors.Surface, ThemeColors.Border, line);
        for (var index = 0; index < TabCount; index++)
        {
            PaintTab(graphics, index);
        }

        base.OnPaint(e);
    }

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _fontHandle?.Dispose();
        }
    }

    private void PaintTab(Graphics graphics, int index)
    {
        var area = GetTabRect(index);
        var isSelected = index == SelectedIndex;
        var page = TabPages[index];
        if (isSelected || index == _hovered)
        {
            using var fill = new SolidBrush(isSelected ? ThemeColors.Surface : ThemeColors.AccentSubtle);
            graphics.FillRectangle(fill, area);
        }

        if (isSelected)
        {
            // Without color, the bar and the outline still show which page is open.
            using var accent = new SolidBrush(ThemeColors.Accent);
            graphics.FillRectangle(accent, area.X, area.Y, area.Width, LogicalToDeviceUnits(3));
            using var border = new Pen(ThemeColors.Border, LogicalToDeviceUnits(1));
            graphics.DrawLine(border, area.X, area.Y, area.X, area.Bottom);
            graphics.DrawLine(border, area.Right - 1, area.Y, area.Right - 1, area.Bottom);
        }

        var color = !Enabled || !page.Enabled ? ThemeColors.DisabledText
            : isSelected ? ThemeColors.Text : index == _hovered ? ThemeColors.SelectedText : ThemeColors.TextMuted;
        var text = area;
        if (ImageList is { } images && GetImageIndex(images, page) is >= 0 and var image)
        {
            var gap = LogicalToDeviceUnits(6);
            var x = RightToLeft == RightToLeft.Yes ? area.Right - gap - images.ImageSize.Width : area.X + gap;
            images.Draw(graphics, x, area.Y + (area.Height - images.ImageSize.Height) / 2, image);
            var used = gap + images.ImageSize.Width;
            text = new Rectangle(RightToLeft == RightToLeft.Yes ? area.X : area.X + used, area.Y, area.Width - used, area.Height);
        }

        TextRenderer.DrawText(
            graphics,
            page.Text,
            Font,
            text,
            color,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix
                | TextFormatFlags.EndEllipsis);

        if (isSelected && Focused && ShowFocusCues)
        {
            Painter.Box(
                graphics,
                Rectangle.Inflate(area, -LogicalToDeviceUnits(4), -LogicalToDeviceUnits(5)),
                0,
                Color.Transparent,
                ThemeColors.Accent,
                LogicalToDeviceUnits(1));
        }
    }

    private static int GetImageIndex(ImageList images, TabPage page) =>
        page.ImageKey is { Length: > 0 } key ? images.Images.IndexOfKey(key) : page.ImageIndex < images.Images.Count ? page.ImageIndex : -1;

    private void SetHovered(int index)
    {
        if (_hovered != index)
        {
            _hovered = index;
            Invalidate();
        }
    }

    private void ApplyTheme()
    {
        base.Padding = new Point(
            LogicalToDeviceUnits(SubhuTheme.Metrics.HorizontalPadding + 2), LogicalToDeviceUnits(SubhuTheme.Density == SubhuDensity.Compact ? 4 : 7));
        ApplyPageColors();
        Invalidate();
    }

    private void ApplyFont()
    {
        if (IsHandleCreated)
        {
            // Windows Forms does not send the font to a control that paints itself.
            _fontHandle?.Dispose();
            _fontHandle = new FontHandle(Font);
            NativeMethods.SetFont(this, _fontHandle.DangerousGetHandle());
        }
    }

    private void ApplyPageColors()
    {
        // Not in the designer: it would write the colors into the form's code.
        if (DesignMode)
        {
            return;
        }

        foreach (TabPage page in TabPages)
        {
            page.UseVisualStyleBackColor = false;
            page.BackColor = ThemeColors.Surface;
            page.ForeColor = ThemeColors.Text;
        }
    }
}
