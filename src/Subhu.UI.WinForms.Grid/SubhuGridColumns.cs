using System.ComponentModel;
using System.Globalization;

namespace Subhu.UI.WinForms;

/// <summary>A column with text.</summary>
/// <param name="title">The title.</param>
/// <param name="dataField">The field of the rows. Leave it empty to use functions.</param>
public sealed class SubhuGridTextColumn(string title, string dataField = "") : SubhuGridColumn(title, dataField)
{
    /// <summary>The largest number of characters the user can type.</summary>
    public int MaxLength { get; set; } = 32767;

    /// <summary>Whether typed characters change to upper or lower case.</summary>
    public CharacterCasing CharacterCasing { get; set; }

    internal override Control CreateEditor() => new SubhuTextBox();

    internal override void LoadEditor(Control editor, object? item)
    {
        var box = (SubhuTextBox)editor;
        (box.MaxLength, box.CharacterCasing, box.TextAlign) = (MaxLength, CharacterCasing, Alignment);
        box.Text = item is null ? string.Empty : GetText(item);
    }

    internal override string? ReadEditor(Control editor, out GridInput input)
    {
        input = new GridInput(editor.Text);
        return null;
    }

    private protected override string Format(object? value) => Convert.ToString(value, CultureInfo.CurrentCulture) ?? string.Empty;
}

/// <summary>A column with numbers.</summary>
public sealed class SubhuGridNumberColumn : SubhuGridColumn
{
    /// <summary>Creates the column.</summary>
    /// <param name="title">The title.</param>
    /// <param name="dataField">The field of the rows. Leave it empty to use functions.</param>
    public SubhuGridNumberColumn(string title, string dataField = "")
        : base(title, dataField) => Alignment = HorizontalAlignment.Right;

    /// <summary>The number of decimals.</summary>
    public int DecimalPlaces
    {
        get;
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegative(value);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(value, SubhuNumberRules.MaxDecimalPlaces);
            field = value;
            NotifyChanged();
        }
    }

    /// <summary>Whether the numbers have group separators.</summary>
    public bool ThousandsSeparator
    {
        get;
        set
        {
            field = value;
            NotifyChanged();
        }
    } = true;

    /// <summary>Whether a zero is shown as an empty cell.</summary>
    public bool BlankWhenZero
    {
        get;
        set
        {
            field = value;
            NotifyChanged();
        }
    }

    /// <summary>The smallest number the user can enter.</summary>
    public decimal Minimum { get; set; } = decimal.MinValue;

    /// <summary>The largest number the user can enter.</summary>
    public decimal Maximum { get; set; } = decimal.MaxValue;

    private SubhuNumberRules GetRules() => new() { DecimalPlaces = DecimalPlaces, ThousandsSeparator = ThousandsSeparator };

    internal override decimal? GetNumber(object item) => ToNumber(GetValue(item));

    internal override IComparable? GetSortKey(object item) => GetNumber(item);

    internal override Func<object, bool>? CreateFilter(string text) =>
        GridFilter.Parse<decimal>(text, GridFilter.TryParseNumber) is { } matches ? item => matches(GetNumber(item)) : null;

    internal override string FormatTotal(decimal value) => GetRules().Format(value, CultureInfo.CurrentCulture);

    internal override Control CreateEditor() => new CellNumericBox();

    internal override void LoadEditor(Control editor, object? item)
    {
        var box = (SubhuNumericBox)editor;
        box.Value = null;
        (box.Minimum, box.Maximum, box.DecimalPlaces, box.ThousandsSeparator) = (Minimum, Maximum, DecimalPlaces, ThousandsSeparator);
        box.Value = item is null ? null : GetNumber(item);
    }

    internal override string? ReadEditor(Control editor, out GridInput input)
    {
        var box = (SubhuNumericBox)editor;
        var isRead = box.Commit();
        input = new GridInput(isRead ? box.Value : null);
        return isRead ? null : box.ActiveError;
    }

    private protected override string Format(object? value) =>
        ToNumber(value) is not { } number || (BlankWhenZero && number == 0) ? string.Empty : FormatTotal(number);

    private static decimal? ToNumber(object? value)
    {
        try
        {
            return value is IConvertible and not string ? Convert.ToDecimal(value, CultureInfo.InvariantCulture) : null;
        }
        catch (Exception exception) when (exception is OverflowException or InvalidCastException)
        {
            return null;
        }
    }

    /// <summary>In a cell, the Up and Down keys go to another row, so the buttons are left out too.</summary>
    [ToolboxItem(false)]
    private sealed class CellNumericBox : SubhuNumericBox
    {
        private protected override int ButtonCount => 0;
    }
}

/// <summary>A column with dates.</summary>
/// <param name="title">The title.</param>
/// <param name="dataField">The field of the rows. Leave it empty to use functions.</param>
public sealed class SubhuGridDateColumn(string title, string dataField = "") : SubhuGridColumn(title, dataField)
{
    /// <summary>The .NET date format. The default is the short date of the current culture.</summary>
    public string DateFormat
    {
        get;
        set
        {
            field = string.IsNullOrWhiteSpace(value) ? "d" : value;
            NotifyChanged();
        }
    } = "d";

    internal override IComparable? GetSortKey(object item) => ToDate(GetValue(item));

    internal override Func<object, bool>? CreateFilter(string text) =>
        GridFilter.Parse<DateTime>(text, GridFilter.TryParseDate) is { } matches ? item => matches(ToDate(GetValue(item))?.Date) : null;

    internal override Control CreateEditor() => new SubhuDatePicker();

    internal override void LoadEditor(Control editor, object? item)
    {
        var picker = (SubhuDatePicker)editor;
        picker.Value = null;
        picker.Format = DateFormat;
        picker.Value = item is null ? null : ToDate(GetValue(item));
    }

    internal override string? ReadEditor(Control editor, out GridInput input)
    {
        var picker = (SubhuDatePicker)editor;
        var isRead = picker.Commit();
        input = new GridInput(isRead ? picker.Value : null);
        return isRead ? null : picker.ActiveError;
    }

    private protected override string Format(object? value) =>
        ToDate(value) is { } date ? date.ToString(DateFormat, CultureInfo.CurrentCulture) : string.Empty;

    private static DateTime? ToDate(object? value) => value switch
    {
        DateTime date => date,
        DateOnly date => date.ToDateTime(TimeOnly.MinValue),
        DateTimeOffset date => date.DateTime,
        _ => null,
    };
}

/// <summary>A column with check boxes. A click or Space changes them.</summary>
public sealed class SubhuGridCheckColumn : SubhuGridColumn
{
    /// <summary>Creates the column.</summary>
    /// <param name="title">The title.</param>
    /// <param name="dataField">The field of the rows. Leave it empty to use functions.</param>
    public SubhuGridCheckColumn(string title, string dataField = "")
        : base(title, dataField) => (Alignment, Width) = (HorizontalAlignment.Center, 80);

    internal bool IsChecked(object item) => GetValue(item) is IConvertible value and not string && Convert.ToBoolean(value, CultureInfo.InvariantCulture);

    internal override IComparable? GetSortKey(object item) => IsChecked(item);

    internal override Func<object, bool>? CreateFilter(string text) =>
        bool.TryParse(text, out var wanted) ? item => IsChecked(item) == wanted : null;

    internal override Control? CreateEditor() => null;

    internal override void LoadEditor(Control editor, object? item)
    {
    }

    internal override string? ReadEditor(Control editor, out GridInput input)
    {
        input = default;
        return null;
    }

    private protected override string Format(object? value) => SubhuText.Get(
        value is IConvertible given and not string && Convert.ToBoolean(given, CultureInfo.InvariantCulture) ? SubhuTextKey.Yes : SubhuTextKey.No);
}

/// <summary>A column in which the user chooses from a short list. The rows store the value, and the cells show its text.</summary>
/// <param name="title">The title.</param>
/// <param name="dataField">The field of the rows. Leave it empty to use functions.</param>
public sealed class SubhuGridChoiceColumn(string title, string dataField = "") : SubhuGridColumn(title, dataField)
{
    private SubhuComboItem[] _choices = [];
    private Dictionary<string, string> _texts = [];

    /// <summary>Sets the choices.</summary>
    /// <typeparam name="T">The type of the source objects.</typeparam>
    /// <param name="source">The source objects, one for each choice.</param>
    /// <param name="text">Returns the text of a choice.</param>
    /// <param name="value">Returns the value of a choice.</param>
    /// <returns>This column, so that calls can be chained.</returns>
    public SubhuGridChoiceColumn SetItems<T>(IEnumerable<T> source, Func<T, string> text, Func<T, object?> value)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(value);
        _choices = [.. source.Select(item => new SubhuComboItem(text(item), value(item)))];
        _texts = new(StringComparer.OrdinalIgnoreCase);
        foreach (var choice in _choices)
        {
            _texts.TryAdd(KeyOf(choice.Value), choice.Text);
        }

        NotifyChanged();
        return this;
    }

    internal override bool IsEmpty(object item) => GetText(item).Length == 0;

    internal override Control CreateEditor() => new SubhuComboBox();

    internal override void LoadEditor(Control editor, object? item)
    {
        var box = (SubhuComboBox)editor;
        box.SetItems(_choices, choice => choice.Text, choice => choice.Value);
        box.SelectedValue = item is null ? null : GetValue(item);
    }

    internal override string? ReadEditor(Control editor, out GridInput input)
    {
        input = new GridInput(((SubhuComboBox)editor).SelectedValue);
        return null;
    }

    private protected override string Format(object? value) =>
        value is not null && _texts.TryGetValue(KeyOf(value), out var text) ? text : string.Empty;

    // As in the combo box: an int finds the same number as a long. An enumeration is stored as a number in tables.
    private static string KeyOf(object? value) =>
        Convert.ToString(value is Enum ? Convert.ToInt64(value, CultureInfo.InvariantCulture) : value, CultureInfo.InvariantCulture) ?? string.Empty;
}

/// <summary>
/// A column in which the user picks a row of a long list with F1, as in a <see cref="SubhuLookupBox"/>. The rows store the key, and
/// the text in a second field.
/// </summary>
/// <param name="title">The title.</param>
/// <param name="dataField">The field with the key. Leave it empty to use functions.</param>
/// <param name="textField">The field with the text that the cells show.</param>
public sealed class SubhuGridLookupColumn(string title, string dataField = "", string textField = "") : SubhuGridColumn(title, dataField)
{
    private GridAccess? _textFunctions;
    private GridAccess? _text;

    /// <summary>Finds the rows to pick from.</summary>
    public SubhuLookupSource? Source { get; set; }

    /// <summary>The field with the text that the cells show.</summary>
    public string TextField { get; } = textField ?? string.Empty;

    internal void SetTextFunctions(GridAccess functions)
    {
        _textFunctions = functions;
        _text = functions;
        NotifyChanged();
    }

    internal override void Connect(PropertyDescriptorCollection? fields)
    {
        base.Connect(fields);
        _text = _textFunctions ?? GridAccess.ForField(fields, TextField);
    }

    internal override void SetValue(object item, GridInput input)
    {
        base.SetValue(item, input.Value is null ? input with { Value = EmptyKey(item) } : input);
        _text?.Write?.Invoke(item, input.Text ?? string.Empty);
    }

    internal override string GetText(object item) => _text is null ? base.GetText(item) : Convert.ToString(_text.Read(item), CultureInfo.CurrentCulture) ?? string.Empty;

    // A key that cannot be null is zero while no row was picked.
    internal override bool IsEmpty(object item) => GetValue(item) is null or "" or 0 or 0L;

    internal override Control CreateEditor() => new CellLookupBox();

    internal override void LoadEditor(Control editor, object? item)
    {
        var box = (CellLookupBox)editor;
        box.Source = Source;
        box.ClearSelection();
        if (item is not null && !IsEmpty(item))
        {
            box.SetSelection(GetValue(item), GetText(item));
        }
    }

    internal override string? ReadEditor(Control editor, out GridInput input)
    {
        var box = (CellLookupBox)editor;
        input = new GridInput(box.SelectedKey, box.Text, box.SelectedItem);
        return box.ValidateInput() ? null : box.ActiveError;
    }

    private protected override string Format(object? value) => Convert.ToString(value, CultureInfo.CurrentCulture) ?? string.Empty;

    private object? EmptyKey(object item) => GetValue(item) switch
    {
        int => 0,
        long => 0L,
        _ => null,
    };
}

/// <summary>In a cell, picking a row with Enter goes to the next cell instead of the next control.</summary>
[ToolboxItem(false)]
internal sealed class CellLookupBox : SubhuLookupBox
{
    public event EventHandler? Accepted;

    private protected override void OnAccepted() => Accepted?.Invoke(this, EventArgs.Empty);
}
