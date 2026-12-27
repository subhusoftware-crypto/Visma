using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Subhu.UI.WinForms.Infrastructure;

namespace Subhu.UI.WinForms;

/// <summary>
/// A drop-down list with the standard data binding members: <see cref="ComboBox.DataSource"/>,
/// <see cref="ListControl.DisplayMember"/>, <see cref="ListControl.ValueMember"/> and
/// <see cref="SelectedValue"/>, or with <see cref="SetItems"/> for a short list. Set <see cref="ComboBox.DropDownStyle"/> to
/// <see cref="ComboBoxStyle.DropDown"/> to let the user type.
/// </summary>
[ToolboxItem(true)]
[Description("A drop-down list with data binding and validation.")]
public class SubhuComboBox : ComboBox, ISubhuEditor
{
    private const int WmPaint = 0x000F;
    private const int WmPrintClient = 0x0318;

    private bool _isEntered;
    private string _errorText = string.Empty;
    private string _requiredError = string.Empty;

    /// <summary>Creates the combo box.</summary>
    public SubhuComboBox()
    {
        base.DrawMode = DrawMode.OwnerDrawFixed;
        base.FlatStyle = FlatStyle.Flat;
        DropDownStyle = ComboBoxStyle.DropDownList;

        // Without it, a combo box with a data source selects the first row when the selection is cleared.
        FormattingEnabled = true;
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

    /// <summary>
    /// The value of the selected row: that of <see cref="ListControl.ValueMember"/>, or <see cref="SubhuComboItem.Value"/>, or the
    /// row itself. Setting a value that is not in the list clears the selection. Whole numbers of different types are equal, and
    /// so are texts that differ only in case, unless another row matches exactly.
    /// </summary>
    [Bindable(true)]
    [Browsable(false)]
    [DefaultValue(null)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public new object? SelectedValue
    {
        get => ValueOf(SelectedItem);
        set => SelectedIndex = IndexOfValue(value);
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
            ChangeError(ref _errorText, value);
        }
    }

    /// <inheritdoc/>
    [Browsable(false)]
    public string ActiveError => _requiredError.Length > 0 ? _requiredError : _errorText;

    /// <inheritdoc/>
    [DefaultValue(false)]
    [Category("Validation")]
    [Description("Whether an empty editor is an error when the form is checked.")]
    public bool IsRequired { get; set; }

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

    /// <summary>The color follows the palette, so the designer does not save it.</summary>
    [Browsable(false)]
    [EditorBrowsable(EditorBrowsableState.Never)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public override Color BackColor
    {
        get => base.BackColor;
        set => base.BackColor = value;
    }

    /// <summary>The color follows the palette, so the designer does not save it.</summary>
    [Browsable(false)]
    [EditorBrowsable(EditorBrowsableState.Never)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public override Color ForeColor
    {
        get => base.ForeColor;
        set => base.ForeColor = value;
    }

    /// <summary>Replaces the rows and clears the selection. It also ends a binding to a data source.</summary>
    /// <typeparam name="T">The type of the source objects.</typeparam>
    /// <param name="source">The source objects, one for each row.</param>
    /// <param name="text">Returns the text of a row.</param>
    /// <param name="value">Returns the value of a row.</param>
    public void SetItems<T>(IEnumerable<T> source, Func<T, string> text, Func<T, object?> value)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(value);

        // Read the source first: when it throws, the old rows stay.
        object[] rows = [.. source.Select(item => new SubhuComboItem(text(item), value(item)))];
        BeginUpdate();
        try
        {
            SelectedIndex = -1;
            DataSource = null;
            DisplayMember = string.Empty;
            ValueMember = string.Empty;
            Items.Clear();
            Items.AddRange(rows);
        }
        finally
        {
            EndUpdate();
        }
    }

    /// <inheritdoc/>
    protected override bool ProcessDialogKey(Keys keyData) => EnterNavigation.TryMove(this, keyData) || base.ProcessDialogKey(keyData);

    /// <inheritdoc/>
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        // Here and not in OnKeyDown, because a form with KeyPreview can take the key first.
        if (keyData == Keys.Space && DropDownStyle == ComboBoxStyle.DropDownList)
        {
            DroppedDown = !DroppedDown;
            return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    /// <inheritdoc/>
    public bool ValidateInput()
    {
        var isMissing = IsRequired && Enabled && SelectedIndex < 0 && (DropDownStyle == ComboBoxStyle.DropDownList || string.IsNullOrWhiteSpace(Text));
        ChangeError(ref _requiredError, isMissing ? SubhuText.Get(SubhuTextKey.IncompleteInput) : null);
        return ActiveError.Length == 0;
    }

    /// <inheritdoc/>
    protected override void OnSelectedIndexChanged(EventArgs e)
    {
        ChangeError(ref _requiredError, null);
        base.OnSelectedIndexChanged(e);
    }

    /// <inheritdoc/>
    protected override void OnTextChanged(EventArgs e)
    {
        ChangeError(ref _requiredError, null);
        base.OnTextChanged(e);
    }

    /// <inheritdoc/>
    protected override void OnEnter(EventArgs e)
    {
        _isEntered = true;
        ApplyTheme();
        base.OnEnter(e);
    }

    /// <inheritdoc/>
    protected override void OnLeave(EventArgs e)
    {
        _isEntered = false;
        ApplyTheme();
        base.OnLeave(e);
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
        else if (m.Msg == WmPrintClient && DropDownStyle != ComboBoxStyle.Simple)
        {
            // Pictures and printouts of a form, for example with DrawToBitmap.
            using var graphics = Graphics.FromHdc(m.WParam);
            PaintFrame(graphics);
        }
    }

    private void PaintFrame(Graphics graphics)
    {
        var button = LogicalToDeviceUnits(24);
        var rightToLeft = RightToLeft == RightToLeft.Yes;
        var fill = Enabled ? ThemeColors.EditorSurface(_isEntered) : ThemeColors.DisabledSurface;
        var hasError = ActiveError.Length > 0;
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

    private void ChangeError(ref string field, string? message)
    {
        var previous = ActiveError;
        field = message ?? string.Empty;
        if (previous != ActiveError)
        {
            Invalidate();
            this.Announce(ActiveError);
            ActiveErrorChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private object? ValueOf(object? row) => row switch
    {
        SubhuComboItem item => item.Value,
        null => null,
        _ => ValueMember.Length > 0 ? FilterItemOnProperty(row, ValueMember) : row,
    };

    private int IndexOfValue(object? value)
    {
        if (value is null or DBNull)
        {
            return -1;
        }

        var wanted = Convert.ToString(value, CultureInfo.InvariantCulture);
        var similar = -1;
        for (var index = 0; index < Items.Count; index++)
        {
            var candidate = ValueOf(Items[index]);
            if (Equals(candidate, value))
            {
                return index;
            }

            if (similar < 0 && candidate is not null && string.Equals(
                Convert.ToString(candidate, CultureInfo.InvariantCulture), wanted, StringComparison.OrdinalIgnoreCase))
            {
                similar = index;
            }
        }

        return similar;
    }

    private void ApplyTheme()
    {
        BackColor = ThemeColors.EditorSurface(_isEntered);
        ForeColor = ThemeColors.Text;
        base.ItemHeight = Math.Clamp(
            Math.Max(LogicalToDeviceUnits(SubhuTheme.Metrics.ControlHeight) - 6, Font.Height + LogicalToDeviceUnits(2)), 1, byte.MaxValue);
        Invalidate();
    }
}
