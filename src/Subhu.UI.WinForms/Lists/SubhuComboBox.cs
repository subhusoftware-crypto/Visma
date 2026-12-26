using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using Subhu.UI.WinForms.Infrastructure;

namespace Subhu.UI.WinForms;

/// <summary>
/// A drop-down list with the standard data binding members: <see cref="ComboBox.DataSource"/>,
/// <see cref="ListControl.DisplayMember"/>, <see cref="ListControl.ValueMember"/> and
/// <see cref="ListControl.SelectedValue"/>. Set <see cref="ComboBox.DropDownStyle"/> to
/// <see cref="ComboBoxStyle.DropDown"/> to let the user type.
/// </summary>
[ToolboxItem(true)]
[Description("A drop-down list with data binding and validation.")]
public class SubhuComboBox : ComboBox, ISubhuEditor
{
    private const int WmPaint = 0x000F;

    private string _errorText = string.Empty;

    /// <summary>Creates the combo box.</summary>
    public SubhuComboBox()
    {
        base.DrawMode = DrawMode.OwnerDrawFixed;
        base.FlatStyle = FlatStyle.Flat;
        DropDownStyle = ComboBoxStyle.DropDownList;
        ThemeSubscription.Attach(this, ApplyTheme);
    }

    /// <inheritdoc/>
    [Browsable(false)]
    public event EventHandler? ActiveErrorChanged;

    /// <summary>Whether the user can type, and how the list is shown.</summary>
    [DefaultValue(ComboBoxStyle.DropDownList)]
    [Category("Appearance")]
    public new ComboBoxStyle DropDownStyle
    {
        get => base.DropDownStyle;
        set => base.DropDownStyle = value;
    }

    /// <inheritdoc/>
    [DefaultValue("")]
    [Category("Validation")]
    [Description("The error shown on the editor. Leave empty when the value is valid.")]
    [AllowNull]
    public string ErrorText
    {
        get => _errorText;
        set
        {
            if (_errorText == (value ?? string.Empty))
            {
                return;
            }

            _errorText = value ?? string.Empty;
            Invalidate();
            this.Announce(_errorText);
            ActiveErrorChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <inheritdoc/>
    [Browsable(false)]
    public string ActiveError => _errorText;

    /// <summary>The control paints its own items, so this property cannot be changed.</summary>
    [Browsable(false)]
    [EditorBrowsable(EditorBrowsableState.Never)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public new DrawMode DrawMode
    {
        get => base.DrawMode;
        set
        {
        }
    }

    /// <summary>The control paints its own outline, so this property cannot be changed.</summary>
    [Browsable(false)]
    [EditorBrowsable(EditorBrowsableState.Never)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public new FlatStyle FlatStyle
    {
        get => base.FlatStyle;
        set
        {
        }
    }

    /// <summary>The height follows the font and density.</summary>
    [Browsable(false)]
    [EditorBrowsable(EditorBrowsableState.Never)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public new int ItemHeight
    {
        get => base.ItemHeight;
        set => base.ItemHeight = value;
    }

    /// <inheritdoc/>
    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        ApplyTheme();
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
    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        // The closed part is painted together with the outline.
        if (e.Index >= 0 && (e.State & DrawItemState.ComboBoxEdit) == 0)
        {
            ItemPainter.Paint(this, e, GetItemText(Items[e.Index]));
        }

        base.OnDrawItem(e);
    }

    /// <inheritdoc/>
    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if (m.Msg == WmPaint && DropDownStyle != ComboBoxStyle.Simple)
        {
            using var graphics = Graphics.FromHwnd(Handle);
            PaintFrame(graphics);
        }
    }

    private void PaintFrame(Graphics graphics)
    {
        var button = LogicalToDeviceUnits(24);
        var rightToLeft = RightToLeft == RightToLeft.Yes;
        var fill = Enabled ? ThemeColors.Surface : ThemeColors.DisabledSurface;
        var hasError = _errorText.Length > 0;
        var border = !Enabled ? ThemeColors.Border
            : hasError ? ThemeColors.Error
            : ContainsFocus ? ThemeColors.Accent : ThemeColors.BorderStrong;

        // The native edit control is a child window. Leave it out so that painting does not erase the text.
        if (DropDownStyle == ComboBoxStyle.DropDown)
        {
            var edit = Rectangle.FromLTRB(
                rightToLeft ? button : LogicalToDeviceUnits(3), LogicalToDeviceUnits(3),
                rightToLeft ? Width - LogicalToDeviceUnits(3) : Width - button, Height - LogicalToDeviceUnits(3));
            graphics.ExcludeClip(edit);
        }

        graphics.Clear(Painter.Backdrop(this));
        Painter.Box(
            graphics,
            ClientRectangle,
            LogicalToDeviceUnits(SubhuTheme.Metrics.CornerRadius),
            fill,
            border,
            LogicalToDeviceUnits(ContainsFocus || hasError ? 2 : 1));

        if (DropDownStyle == ComboBoxStyle.DropDownList)
        {
            var text = rightToLeft
                ? Rectangle.FromLTRB(button, 0, Width - LogicalToDeviceUnits(4), Height)
                : Rectangle.FromLTRB(LogicalToDeviceUnits(4), 0, Width - button, Height);
            ItemPainter.PaintText(this, graphics, text, SelectedIndex >= 0 ? GetItemText(SelectedItem) : string.Empty, selected: false);
        }

        var area = new Rectangle(rightToLeft ? 0 : Width - button, 0, button, Height);
        Painter.Chevron(graphics, area, Enabled ? ThemeColors.TextMuted : ThemeColors.DisabledText, up: false, this.Scale());
    }

    private void ApplyTheme()
    {
        BackColor = ThemeColors.Surface;
        ForeColor = ThemeColors.Text;
        base.ItemHeight = Math.Clamp(
            Math.Max(LogicalToDeviceUnits(SubhuTheme.Metrics.ControlHeight) - 6, Font.Height + LogicalToDeviceUnits(2)), 1, byte.MaxValue);
        Invalidate();
    }
}
