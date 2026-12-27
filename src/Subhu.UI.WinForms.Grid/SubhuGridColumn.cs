using System.ComponentModel;
using System.Data;
using System.Globalization;

namespace Subhu.UI.WinForms;

/// <summary>What the totals line of a <see cref="SubhuDataGrid"/> shows for a column.</summary>
public enum SubhuGridTotal
{
    /// <summary>Nothing.</summary>
    None,

    /// <summary>The sum of the values.</summary>
    Sum,

    /// <summary>The number of rows.</summary>
    Count,

    /// <summary>The average of the rows that have a value.</summary>
    Average,

    /// <summary>The smallest value.</summary>
    Minimum,

    /// <summary>The largest value.</summary>
    Maximum,
}

/// <summary>
/// A column of a <see cref="SubhuDataGrid"/>. It reads and writes a field by name, or with functions: see
/// <see cref="SubhuGridColumnExtensions"/>.
/// </summary>
public abstract class SubhuGridColumn
{
    private GridAccess? _functions;
    private GridAccess? _access;

    private protected SubhuGridColumn(string title, string dataField)
    {
        ArgumentNullException.ThrowIfNull(title);
        ArgumentNullException.ThrowIfNull(dataField);
        Title = title;
        DataField = dataField;
    }

    /// <summary>The title.</summary>
    public string Title
    {
        get;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            field = value;
            NotifyChanged();
        }
    }

    /// <summary>The name of a property, or of a column of a table. Empty when functions are used.</summary>
    public string DataField { get; }

    /// <summary>The width in logical pixels. The user can change it.</summary>
    public int Width
    {
        get;
        set
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(value, 20);
            field = value;
            NotifyChanged();
        }
    } = 120;

    /// <summary>Whether the column takes the space that is left. <see cref="Width"/> is then the smallest width.</summary>
    public bool FillsSpace
    {
        get;
        set
        {
            field = value;
            NotifyChanged();
        }
    }

    /// <summary>Whether the column is shown. The user can change it with a right click on a title.</summary>
    public bool IsVisible
    {
        get;
        set
        {
            field = value;
            NotifyChanged();
        }
    } = true;

    /// <summary>The side on which the values are placed.</summary>
    public HorizontalAlignment Alignment
    {
        get;
        set
        {
            field = value;
            NotifyChanged();
        }
    }

    /// <summary>Whether the user cannot change the values. A field that cannot be written is always read-only.</summary>
    public bool IsReadOnly { get; set; }

    /// <summary>Whether an empty cell is an error. A zero is a value.</summary>
    public bool IsRequired
    {
        get;
        set
        {
            field = value;
            NotifyChanged();
        }
    }

    /// <summary>Whether a click on the title sorts the rows.</summary>
    public bool CanSort { get; set; } = true;

    /// <summary>Whether the filter row has a filter for this column.</summary>
    public bool CanFilter
    {
        get;
        set
        {
            field = value;
            NotifyChanged();
        }
    } = true;

    /// <summary>What the totals line shows. Columns without numbers can only show <see cref="SubhuGridTotal.Count"/>.</summary>
    public SubhuGridTotal Total
    {
        get;
        set
        {
            field = value;
            NotifyChanged();
        }
    }

    /// <summary>
    /// The filter: a part of the text, or for numbers and dates also <c>&gt;100</c>, <c>&lt;=5</c> or <c>10..20</c>. A check box uses
    /// <c>true</c> and <c>false</c>. A filter that cannot be read has no effect.
    /// </summary>
    public string FilterText
    {
        get;
        set
        {
            value ??= string.Empty;
            if (field != value)
            {
                field = value;
                Grid?.OnFilterChanged(this);
            }
        }
    } = string.Empty;

    internal SubhuDataGrid? Grid { get; set; }

    /// <summary>The column of the native grid while this column is in a grid.</summary>
    internal DataGridViewColumn? Native { get; set; }

    internal bool CanWrite => !IsReadOnly && _access?.Write is not null;

    /// <summary>Whether <see cref="FilterText"/> is not empty and cannot be read.</summary>
    internal bool HasWrongFilter => FilterText.Trim().Length > 0 && CreateFilter(FilterText.Trim()) is null;

    internal void SetFunctions(GridAccess functions)
    {
        _functions = functions;
        _access = functions;
        NotifyChanged();
    }

    internal virtual void Connect(PropertyDescriptorCollection? fields) => _access = _functions ?? GridAccess.ForField(fields, DataField);

    internal object? GetValue(object item) => _access?.Read(item) is { } value and not DBNull ? value : null;

    /// <summary>Writes the value from an editor. It throws when the row refuses the value.</summary>
    internal virtual void SetValue(object item, GridInput input) => _access!.Write!(item, input.Value);

    internal virtual string GetText(object item) => Format(GetValue(item));

    internal virtual bool IsEmpty(object item) => GetValue(item) is null or "";

    internal virtual IComparable? GetSortKey(object item) => GetText(item);

    /// <summary>Returns the number for a total.</summary>
    internal virtual decimal? GetNumber(object item) => null;

    /// <summary>Returns the condition for a filter that is not empty, or <see langword="null"/> when it cannot be read.</summary>
    internal virtual Func<object, bool>? CreateFilter(string text) =>
        item => SubhuFilter.IsMatch(GetText(item), text, SubhuFilterMode.Contains);

    internal virtual string FormatTotal(decimal value) => value.ToString("N2", CultureInfo.CurrentCulture);

    /// <summary>Creates the editor for the cells, or returns <see langword="null"/> when a cell has none.</summary>
    internal abstract Control? CreateEditor();

    /// <summary>Shows a value in the editor.</summary>
    internal abstract void LoadEditor(Control editor, object? item);

    /// <summary>Reads the editor. It returns the error, or <see langword="null"/>.</summary>
    internal abstract string? ReadEditor(Control editor, out GridInput input);

    private protected abstract string Format(object? value);

    private protected void NotifyChanged() => Grid?.OnColumnChanged(this);
}

/// <summary>What the user entered in a cell.</summary>
/// <param name="Value">The value.</param>
/// <param name="Text">The text of a lookup.</param>
/// <param name="PickedItem">The row picked in a lookup.</param>
internal readonly record struct GridInput(object? Value, string? Text = null, object? PickedItem = null);

/// <summary>Reads and writes one field of a row.</summary>
internal sealed record GridAccess(Func<object, object?> Read, Action<object, object?>? Write)
{
    public static GridAccess? ForField(PropertyDescriptorCollection? fields, string name)
    {
        if (fields is null || name.Length == 0)
        {
            return null;
        }

        var field = fields.Find(name, ignoreCase: false) ?? fields.Find(name, ignoreCase: true)
            ?? throw new ArgumentException($"The rows have no field '{name}'.");
        return new GridAccess(
            field.GetValue!,
            field.IsReadOnly ? null : (item, value) => field.SetValue(item, item is DataRowView view
                ? ConvertForTable(value, field.PropertyType, view.Row.Table.Columns[field.Name])
                : ConvertTo(value, field.PropertyType)));
    }

    public static GridAccess ForFunctions<TRow, TValue>(Func<TRow, TValue> read, Action<TRow, TValue>? write) => new(
        item => read((TRow)item),
        write is null ? null : (item, value) => write((TRow)item, (TValue)ConvertTo(value, typeof(TValue))!));

    private static object ConvertForTable(object? value, Type type, DataColumn? column) =>
        value is null or "" && column is not { AllowDBNull: false } ? DBNull.Value
        : value is null && type != typeof(string) ? throw new GridInputException(SubhuTextKey.IncompleteInput)
        : ConvertTo(value, type)!;

    private static object? ConvertTo(object? value, Type type)
    {
        var target = Nullable.GetUnderlyingType(type) ?? type;
        if (value is null)
        {
            return type == typeof(string) ? string.Empty
                : !type.IsValueType || target != type ? null
                : throw new GridInputException(SubhuTextKey.IncompleteInput);
        }

        if (target.IsInstanceOfType(value))
        {
            return value;
        }

        try
        {
            return value switch
            {
                DateTime date when target == typeof(DateOnly) => DateOnly.FromDateTime(date),
                DateTime date when target == typeof(DateTimeOffset) => new DateTimeOffset(date),
                _ when target.IsEnum => Enum.ToObject(target, value),
                _ => Convert.ChangeType(value, target, CultureInfo.CurrentCulture),
            };
        }
        catch (Exception exception) when (exception is FormatException or OverflowException or InvalidCastException or ArgumentException)
        {
            throw new GridInputException(SubhuTextKey.InvalidInput);
        }
    }
}

/// <summary>A value that does not fit in the field of a row.</summary>
internal sealed class GridInputException(SubhuTextKey key) : Exception(SubhuText.Get(key));

/// <summary>Functions that read and write the cells of a column, instead of a field name.</summary>
public static class SubhuGridColumnExtensions
{
    /// <summary>
    /// Reads the column with a function: <c>.From((Line line) =&gt; line.Quantity, (line, value) =&gt; line.Quantity = value)</c>.
    /// </summary>
    /// <typeparam name="TColumn">The type of the column.</typeparam>
    /// <typeparam name="TRow">The type of the rows.</typeparam>
    /// <typeparam name="TValue">The type of the values.</typeparam>
    /// <param name="column">The column.</param>
    /// <param name="read">Returns the value of a row.</param>
    /// <param name="write">Changes the value of a row. Without it, the column is read-only.</param>
    /// <returns>The column, so that calls can be chained.</returns>
    public static TColumn From<TColumn, TRow, TValue>(this TColumn column, Func<TRow, TValue> read, Action<TRow, TValue>? write = null)
        where TColumn : SubhuGridColumn
        where TRow : class
    {
        ArgumentNullException.ThrowIfNull(column);
        ArgumentNullException.ThrowIfNull(read);
        column.SetFunctions(GridAccess.ForFunctions(read, write));
        return column;
    }

    /// <summary>Reads and writes the text of a lookup column with functions, instead of its text field.</summary>
    /// <typeparam name="TRow">The type of the rows.</typeparam>
    /// <param name="column">The column.</param>
    /// <param name="read">Returns the text of a row.</param>
    /// <param name="write">Changes the text of a row after the user picked another one.</param>
    /// <returns>The column, so that calls can be chained.</returns>
    public static SubhuGridLookupColumn TextFrom<TRow>(
        this SubhuGridLookupColumn column, Func<TRow, string?> read, Action<TRow, string>? write = null)
        where TRow : class
    {
        ArgumentNullException.ThrowIfNull(column);
        ArgumentNullException.ThrowIfNull(read);
        column.SetTextFunctions(GridAccess.ForFunctions(read, write is null ? null : (row, text) => write(row, text ?? string.Empty)));
        return column;
    }
}
