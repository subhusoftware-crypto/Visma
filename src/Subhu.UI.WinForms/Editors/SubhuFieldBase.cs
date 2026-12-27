using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using Subhu.UI.WinForms.Infrastructure;

namespace Subhu.UI.WinForms;

/// <summary>
/// The frame around a native text box: outline, focus and error states, and optional buttons at the end.
/// The native control inside provides text input, IME, clipboard and screen reader support.
/// </summary>
[ToolboxItem(false)]
[DefaultEvent(nameof(TextChanged))]
[DefaultProperty(nameof(Text))]
public abstract class SubhuFieldBase : ContainerControl, ISubhuEditor
{
    private const int GlyphSize = 14;

    private readonly TextBoxBase _inner;
    private string _errorText = string.Empty;
    private string _inputError = string.Empty;
    private string _requiredError = string.Empty;

    private protected SubhuFieldBase(TextBoxBase inner)
    {
        _inner = inner;
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw,
            true);

        inner.BorderStyle = BorderStyle.None;
        inner.TextChanged += (_, _) =>
        {
            ClearRequiredError();
            OnTextChanged(EventArgs.Empty);
        };
        inner.KeyDown += (_, e) => OnKeyDown(e);
        inner.KeyPress += (_, e) => OnKeyPress(e);
        inner.KeyUp += (_, e) => OnKeyUp(e);
        inner.Enter += (_, _) => UpdateAccessibility();
        Controls.Add(inner);

        Width = 200;
        ThemeSubscription.Attach(this, ApplyTheme);
    }

    /// <inheritdoc/>
    [Browsable(false)]
    public event EventHandler? ActiveErrorChanged;

    /// <summary>The text in the editor.</summary>
    [AllowNull]
    [Bindable(true)]
    [Browsable(true)]
    [EditorBrowsable(EditorBrowsableState.Always)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    [DefaultValue("")]
    [Category("Appearance")]
    public override string Text
    {
        get => _inner.Text;
        set => _inner.Text = value;
    }

    /// <summary>Whether the user can select and copy, but not change, the text.</summary>
    [DefaultValue(false)]
    [Category("Behavior")]
    [Description("Whether the user can select and copy, but not change, the text.")]
    public bool ReadOnly
    {
        get => _inner.ReadOnly;
        set
        {
            _inner.ReadOnly = value;
            ApplyColors();
        }
    }

    /// <inheritdoc/>
    [DefaultValue("")]
    [Category("Validation")]
    [Description("The error shown on the editor. Leave empty when the value is valid.")]
    [AllowNull]
    public string ErrorText
    {
        get => _errorText;
        set => ChangeError(ref _errorText, value);
    }

    /// <inheritdoc/>
    [Browsable(false)]
    public string ActiveError =>
        _inputError.Length > 0 ? _inputError : _requiredError.Length > 0 ? _requiredError : _errorText;

    /// <inheritdoc/>
    [DefaultValue(false)]
    [Category("Validation")]
    [Description("Whether an empty editor is an error when the form is checked.")]
    public bool IsRequired { get; set; }

    /// <inheritdoc/>
    protected override Size DefaultSize => new(200, SubhuMetrics.For(SubhuDensity.Comfortable).ControlHeight);

    /// <summary>Whether the editor's height is free instead of set by the density.</summary>
    private protected virtual bool HasFreeHeight => false;

    /// <summary>Whether the user is in the editor. It stays set while another window is active.</summary>
    private protected bool IsEntered { get; private set; }

    /// <summary>The number of button cells at the end of the editor.</summary>
    private protected virtual int ButtonCount => 0;

    private int ButtonWidth => LogicalToDeviceUnits(24);

    /// <summary>Selects all text.</summary>
    public void SelectAll() => _inner.SelectAll();

    /// <inheritdoc/>
    public bool ValidateInput()
    {
        CheckInput();
        var isMissing = IsRequired && !ReadOnly && Enabled && _inputError.Length == 0 && !HasValue;
        ChangeError(ref _requiredError, isMissing ? SubhuText.Get(SubhuTextKey.IncompleteInput) : null);
        return ActiveError.Length == 0;
    }

    /// <summary>Whether the editor is filled in, for <see cref="IsRequired"/>.</summary>
    private protected virtual bool HasValue => !string.IsNullOrWhiteSpace(Text);

    /// <summary>Checks the typed text and calls <see cref="SetInputError"/>.</summary>
    private protected virtual void CheckInput()
    {
    }

    private protected void ClearRequiredError() => ChangeError(ref _requiredError, null);

    /// <summary>Sets or clears the error caused by the typed text itself.</summary>
    private protected void SetInputError(string? message) => ChangeError(ref _inputError, message);

    /// <summary>Paints a button cell.</summary>
    private protected virtual void PaintButton(Graphics graphics, int index, Rectangle area, Color color)
    {
    }

    /// <summary>Handles a click on a button cell.</summary>
    private protected virtual void OnButtonClick(int index)
    {
    }

    private protected Rectangle GetButtonArea(int index)
    {
        var fromEnd = ButtonCount - index;
        var x = RightToLeft == RightToLeft.Yes ? (fromEnd - 1) * ButtonWidth + 1 : Width - fromEnd * ButtonWidth - 1;
        return new Rectangle(x, 1, ButtonWidth, Height - 2);
    }

    /// <inheritdoc/>
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        UpdateAccessibility();
    }

    /// <inheritdoc/>
    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        _inner.Focus();
    }

    /// <inheritdoc/>
    protected override void OnEnter(EventArgs e)
    {
        IsEntered = true;
        ApplyColors();
        base.OnEnter(e);
    }

    /// <inheritdoc/>
    protected override void OnLeave(EventArgs e)
    {
        IsEntered = false;
        ApplyColors();
        base.OnLeave(e);
    }

    /// <inheritdoc/>
    protected override bool ProcessDialogKey(Keys keyData) => EnterNavigation.TryMove(this, keyData) || base.ProcessDialogKey(keyData);

    /// <inheritdoc/>
    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        ApplyColors();
    }

    /// <inheritdoc/>
    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        ApplySize();
    }

    /// <inheritdoc/>
    protected override void OnRightToLeftChanged(EventArgs e)
    {
        base.OnRightToLeftChanged(e);
        ApplySize();
    }

    /// <inheritdoc/>
    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        ApplySize();
    }

    /// <inheritdoc/>
    protected override void SetBoundsCore(int x, int y, int width, int height, BoundsSpecified specified)
    {
        // The base constructor can set the bounds before the inner control exists.
        if (_inner is not null && !HasFreeHeight)
        {
            height = FixedHeight();
        }

        base.SetBoundsCore(x, y, width, height, specified);
    }

    /// <inheritdoc/>
    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        if (_inner is null)
        {
            return;
        }

        var padding = LogicalToDeviceUnits(SubhuTheme.Metrics.HorizontalPadding);
        var end = ButtonCount > 0 ? ButtonCount * ButtonWidth + LogicalToDeviceUnits(2) : padding;
        if (ActiveError.Length > 0)
        {
            end += LogicalToDeviceUnits(GlyphSize + 6);
        }

        var width = Math.Max(0, Width - padding - end);
        var x = RightToLeft == RightToLeft.Yes ? end : padding;
        if (HasFreeHeight)
        {
            var inset = LogicalToDeviceUnits(6);
            _inner.SetBounds(x, inset, width, Math.Max(0, Height - 2 * inset));
        }
        else
        {
            var height = _inner.PreferredHeight;
            _inner.SetBounds(x, (Height - height) / 2, width, height);
        }
    }

    /// <inheritdoc/>
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        _inner.Focus();
        if (e.Button != MouseButtons.Left || ReadOnly)
        {
            return;
        }

        for (var index = 0; index < ButtonCount; index++)
        {
            if (GetButtonArea(index).Contains(e.Location))
            {
                OnButtonClick(index);
                return;
            }
        }
    }

    /// <inheritdoc/>
    protected override void OnPaint(PaintEventArgs e)
    {
        var graphics = e.Graphics;
        graphics.Clear(Painter.Backdrop(this));

        var hasError = ActiveError.Length > 0;
        var emphasized = ContainsFocus || hasError;
        var border = hasError ? ThemeColors.Error : ContainsFocus ? ThemeColors.Accent : ThemeColors.BorderStrong;
        Painter.Box(
            graphics,
            ClientRectangle,
            LogicalToDeviceUnits(SubhuTheme.Metrics.CornerRadius),
            _inner.BackColor,
            Enabled ? border : ThemeColors.Border,
            LogicalToDeviceUnits(emphasized ? 2 : 1));

        var buttonColor = Enabled && !ReadOnly ? ThemeColors.TextMuted : ThemeColors.DisabledText;
        for (var index = 0; index < ButtonCount; index++)
        {
            PaintButton(graphics, index, GetButtonArea(index), buttonColor);
        }

        if (hasError)
        {
            var size = LogicalToDeviceUnits(GlyphSize);
            var gap = LogicalToDeviceUnits(4);
            var x = RightToLeft == RightToLeft.Yes ? _inner.Left - size - gap : _inner.Right + gap;
            var y = HasFreeHeight ? LogicalToDeviceUnits(8) : (Height - size) / 2;
            Painter.SeverityGlyph(
                graphics, new Rectangle(x, y, size, size), SubhuSeverity.Error, ThemeColors.Error, ThemeColors.OnAccent, this.Scale());
        }

        base.OnPaint(e);
    }

    private int FixedHeight() =>
        Math.Max(LogicalToDeviceUnits(SubhuTheme.Metrics.ControlHeight), _inner.PreferredHeight + LogicalToDeviceUnits(8));

    private void ApplyTheme()
    {
        ApplyColors();
        ApplySize();
    }

    private void ApplyColors()
    {
        _inner.BackColor = Enabled && !ReadOnly ? ThemeColors.EditorSurface(IsEntered) : ThemeColors.DisabledSurface;
        _inner.ForeColor = Enabled ? ThemeColors.Text : ThemeColors.DisabledText;
        _inner.Invalidate(); // The color of the hint can change alone.
        Invalidate();
    }

    private void ApplySize()
    {
        if (!HasFreeHeight)
        {
            Height = FixedHeight();
        }

        PerformLayout();
        Invalidate();
    }

    private void ChangeError(ref string field, string? message)
    {
        var previous = ActiveError;
        field = message ?? string.Empty;
        if (previous == ActiveError)
        {
            return;
        }

        UpdateAccessibility();
        PerformLayout();
        Invalidate();
        _inner.Announce(ActiveError);
        ActiveErrorChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Screen readers read the inner control, which cannot find the label before the outer control by itself.
    /// </summary>
    private void UpdateAccessibility()
    {
        _inner.AccessibleName = AccessibleName
            ?? (Parent?.GetNextControl(this, forward: false) as Label)?.Text.Replace("&", string.Empty, StringComparison.Ordinal);
        _inner.AccessibleDescription = ActiveError.Length > 0 ? ActiveError : AccessibleDescription;
    }
}
