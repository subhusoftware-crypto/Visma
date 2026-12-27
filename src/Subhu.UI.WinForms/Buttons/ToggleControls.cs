using System.ComponentModel;
using Subhu.UI.WinForms.Infrastructure;

namespace Subhu.UI.WinForms;

/// <summary>A check box with two or three states.</summary>
[ToolboxItem(true)]
[Description("A check box with two or three states.")]
public class SubhuCheckBox : CheckBox
{
    /// <summary>Creates the check box.</summary>
    public SubhuCheckBox()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        AutoSize = true;
        ThemeSubscription.Attach(this, () => TogglePainter.Refresh(this));
    }

    /// <summary>Whether the control changes its size to fit the text.</summary>
    [DefaultValue(true)]
    public override bool AutoSize
    {
        get => base.AutoSize;
        set => base.AutoSize = value;
    }

    /// <summary>The width of the glyph in logical pixels.</summary>
    private protected virtual int GlyphWidth => 16;

    /// <inheritdoc/>
    public override Size GetPreferredSize(Size proposedSize) => this.Constrain(TogglePainter.Measure(this, GlyphWidth));

    /// <inheritdoc/>
    protected override bool ProcessDialogKey(Keys keyData) => EnterNavigation.TryMove(this, keyData) || base.ProcessDialogKey(keyData);

    /// <inheritdoc/>
    protected override void OnPaint(PaintEventArgs e)
    {
        var glyph = TogglePainter.PaintText(this, e.Graphics, GlyphWidth, Focused && ShowFocusCues, UseMnemonic, ShowKeyboardCues);
        PaintGlyph(e.Graphics, glyph);
    }

    private protected virtual void PaintGlyph(Graphics graphics, Rectangle glyph)
    {
        var filled = CheckState != CheckState.Unchecked;
        var (fill, border, mark) = TogglePainter.GetColors(Enabled, filled);
        Painter.Box(graphics, glyph, LogicalToDeviceUnits(3), fill, border, LogicalToDeviceUnits(1));

        if (CheckState == CheckState.Checked)
        {
            Painter.Check(graphics, glyph, mark, this.Scale());
        }
        else if (CheckState == CheckState.Indeterminate)
        {
            using var brush = new SolidBrush(mark);
            var height = LogicalToDeviceUnits(2);
            var inset = LogicalToDeviceUnits(4);
            graphics.FillRectangle(brush, glyph.X + inset, glyph.Y + (glyph.Height - height) / 2, glyph.Width - 2 * inset, height);
        }
    }
}

/// <summary>An on/off switch. Use it for settings that apply at once.</summary>
[ToolboxItem(true)]
[Description("An on/off switch for settings that apply at once.")]
public class SubhuToggleSwitch : SubhuCheckBox
{
    /// <summary>A switch has two states, so this property has no effect.</summary>
    [Browsable(false)]
    [EditorBrowsable(EditorBrowsableState.Never)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public new bool ThreeState
    {
        get => false;
        set
        {
        }
    }

    private protected override int GlyphWidth => 34;

    private protected override void PaintGlyph(Graphics graphics, Rectangle glyph)
    {
        var (fill, border, mark) = TogglePainter.GetColors(Enabled, Checked);
        Painter.Box(graphics, glyph, glyph.Height / 2, fill, border, LogicalToDeviceUnits(1));

        var inset = LogicalToDeviceUnits(4);
        var size = glyph.Height - 2 * inset;
        var atRight = Checked != (RightToLeft == RightToLeft.Yes);
        var knob = new Rectangle(atRight ? glyph.Right - inset - size : glyph.X + inset, glyph.Y + inset, size, size);
        Painter.Box(graphics, knob, size / 2, Checked ? mark : border, Checked ? mark : border, 1);
    }
}

/// <summary>One option of a group. Radio buttons in the same container form a group.</summary>
[ToolboxItem(true)]
[Description("One option of a group.")]
public class SubhuRadioButton : RadioButton
{
    private const int GlyphWidth = 16;

    /// <summary>Creates the radio button.</summary>
    public SubhuRadioButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        AutoSize = true;
        ThemeSubscription.Attach(this, () => TogglePainter.Refresh(this));
    }

    /// <summary>Whether the control changes its size to fit the text.</summary>
    [DefaultValue(true)]
    public override bool AutoSize
    {
        get => base.AutoSize;
        set => base.AutoSize = value;
    }

    /// <inheritdoc/>
    public override Size GetPreferredSize(Size proposedSize) => this.Constrain(TogglePainter.Measure(this, GlyphWidth));

    /// <inheritdoc/>
    protected override bool ProcessDialogKey(Keys keyData) => EnterNavigation.TryMove(this, keyData) || base.ProcessDialogKey(keyData);

    /// <inheritdoc/>
    protected override void OnPaint(PaintEventArgs e)
    {
        var glyph = TogglePainter.PaintText(this, e.Graphics, GlyphWidth, Focused && ShowFocusCues, UseMnemonic, ShowKeyboardCues);
        var (fill, border, mark) = TogglePainter.GetColors(Enabled, Checked);
        Painter.Box(e.Graphics, glyph, glyph.Height / 2, fill, border, LogicalToDeviceUnits(1));
        if (Checked)
        {
            var dot = Rectangle.Inflate(glyph, -LogicalToDeviceUnits(5), -LogicalToDeviceUnits(5));
            Painter.Box(e.Graphics, dot, dot.Height / 2, mark, mark, 1);
        }
    }
}
