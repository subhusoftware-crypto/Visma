using System.ComponentModel;
using System.Globalization;

namespace Subhu.UI.WinForms;

/// <summary>
/// An editor whose text stands for a typed value. Text is read when focus leaves, when the user presses Enter,
/// and when code reads <see cref="Value"/>. Text that cannot be read stays visible with an error, and
/// <see cref="Value"/> keeps its last valid value.
/// </summary>
/// <typeparam name="T">The value type.</typeparam>
[ToolboxItem(false)]
[DefaultEvent(nameof(ValueChanged))]
[DefaultProperty(nameof(Value))]
public abstract class SubhuValueBox<T> : SubhuTextBoxBase
    where T : struct, IEquatable<T>
{
    private T? _value;
    private bool _pending;
    private bool _updatingText;

    private protected SubhuValueBox()
    {
    }

    /// <summary>Raised when <see cref="Value"/> changes.</summary>
    [Category("Property Changed")]
    [Description("Raised when the value changes.")]
    public event EventHandler? ValueChanged;

    /// <summary>The value, or <see langword="null"/> when the editor is empty.</summary>
    [Bindable(true)]
    [DefaultValue(null)]
    [Category("Data")]
    [Description("The value. Empty when the editor has no value.")]
    public T? Value
    {
        get
        {
            Commit();
            return _value;
        }

        set
        {
            _pending = false;
            SetInputError(null);
            Store(value is { } given ? Coerce(given) : null);
            ShowValue();
        }
    }

    /// <summary>The formatted value. Change <see cref="Value"/> instead of this property in the designer.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public override string Text
    {
        get => base.Text;
        set => base.Text = value;
    }

    /// <summary>Reads the typed text now.</summary>
    /// <returns><see langword="false"/> when the text is not a valid value.</returns>
    public bool Commit()
    {
        if (!_pending)
        {
            return HasValidInput;
        }

        _pending = false;
        if (!TryRead(Text, out var value, out var error))
        {
            HasValidInput = false;
            SetInputError(error);
            return false;
        }

        HasValidInput = true;
        SetInputError(null);
        Store(value);
        ShowValue();
        return true;
    }

    private protected bool HasValidInput { get; private set; } = true;

    private protected override bool HasValue => _value is not null;

    private protected override void CheckInput() => Commit();

    private protected static CultureInfo Culture => CultureInfo.CurrentCulture;

    private protected abstract bool TryRead(string text, out T? value, out string? error);

    private protected abstract string Write(T value);

    /// <summary>Adjusts a value that code assigns.</summary>
    private protected virtual T Coerce(T value) => value;

    /// <summary>Returns the value for the Up and Down keys, or <see langword="null"/> when there is none.</summary>
    private protected abstract T? Step(T? value, bool up);

    private protected void StepValue(bool up)
    {
        if (!ReadOnly && Enabled && Commit() && Step(_value, up) is { } next)
        {
            Value = next;
            SelectAll();
        }
    }

    /// <summary>Formats the value again, unless the user has typed something that is not read yet or not valid.</summary>
    private protected void RefreshText()
    {
        if (!_pending && HasValidInput)
        {
            ShowValue();
        }
    }

    private protected void ShowValue()
    {
        HasValidInput = true;
        _updatingText = true;
        base.Text = _value is { } value ? Write(value) : string.Empty;
        _updatingText = false;
    }

    /// <inheritdoc/>
    protected override void OnTextChanged(EventArgs e)
    {
        if (!_updatingText)
        {
            _pending = true;
        }

        base.OnTextChanged(e);
    }

    /// <inheritdoc/>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!e.Handled && e.Modifiers == Keys.None && e.KeyCode is Keys.Up or Keys.Down)
        {
            StepValue(e.KeyCode == Keys.Up);
            e.Handled = true;
        }
    }

    /// <inheritdoc/>
    protected override bool ProcessDialogKey(Keys keyData)
    {
        // The accept button runs without moving focus, so read the text before it does.
        if (keyData == Keys.Enter)
        {
            Commit();
        }

        return base.ProcessDialogKey(keyData);
    }

    /// <inheritdoc/>
    protected override void OnValidating(CancelEventArgs e)
    {
        Commit();
        base.OnValidating(e);
    }

    /// <summary>Raises <see cref="ValueChanged"/>.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnValueChanged(EventArgs e) => ValueChanged?.Invoke(this, e);

    private void Store(T? value)
    {
        if (!EqualityComparer<T?>.Default.Equals(_value, value))
        {
            _value = value;
            OnValueChanged(EventArgs.Empty);
        }
    }
}
