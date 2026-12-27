using System.Globalization;

namespace Subhu.UI.WinForms;

/// <summary>The rows of a <see cref="SubhuLookupBox"/>. Create a <see cref="SubhuLookupSource{T}"/>.</summary>
public abstract class SubhuLookupSource
{
    private protected SubhuLookupSource()
    {
    }

    /// <summary>The title of the search window, for example <c>Customers</c>.</summary>
    public string Title { get; set; } = string.Empty;

    internal abstract IReadOnlyList<LookupColumn> Columns { get; }

    internal abstract Task<IReadOnlyList<LookupRow>> SearchAsync(string query, int maximum, CancellationToken cancellationToken);
}

/// <summary>Finds the rows of a <see cref="SubhuLookupBox"/> and says how to show them.</summary>
/// <typeparam name="T">The type of a row.</typeparam>
public sealed class SubhuLookupSource<T> : SubhuLookupSource
    where T : notnull
{
    private readonly Func<string, int, CancellationToken, Task<IReadOnlyList<T>>> _search;
    private readonly Func<T, object> _key;
    private readonly Func<T, string> _text;
    private readonly List<LookupColumn> _columns = [];
    private readonly List<Func<T, string>> _cells = [];

    /// <summary>Uses a search function, for example a database query.</summary>
    /// <param name="search">
    /// Gets the typed text, the largest number of rows to return and a token that is canceled when the search is out of date. An
    /// empty text asks for the first rows. It is called on the UI thread and must not block it.
    /// </param>
    /// <param name="key">Returns the key of a row, for example its ID.</param>
    /// <param name="text">Returns the text that the editor shows for a row.</param>
    public SubhuLookupSource(
        Func<string, int, CancellationToken, Task<IReadOnlyList<T>>> search, Func<T, object> key, Func<T, string> text)
    {
        ArgumentNullException.ThrowIfNull(search);
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(text);
        (_search, _key, _text) = (search, key, text);
    }

    /// <summary>Uses rows in memory. A row matches when its text or one of its columns contains the typed text.</summary>
    /// <param name="items">The rows. They are read again for each search.</param>
    /// <param name="key">Returns the key of a row, for example its ID.</param>
    /// <param name="text">Returns the text that the editor shows for a row.</param>
    public SubhuLookupSource(IEnumerable<T> items, Func<T, object> key, Func<T, string> text)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(text);
        (_key, _text) = (key, text);
        _search = (query, maximum, _) => Task.FromResult<IReadOnlyList<T>>([.. items.Where(item => IsMatch(item, query)).Take(maximum)]);
    }

    /// <summary>Adds a column. Without columns, the window shows the text of the rows.</summary>
    /// <param name="title">The title of the column.</param>
    /// <param name="width">The width in logical pixels. The last column also takes the space that is left.</param>
    /// <param name="value">Returns the value of the column for a row.</param>
    /// <param name="format">A .NET format for numbers and dates, for example <c>N2</c>.</param>
    /// <param name="alignment">The side on which the values are placed.</param>
    /// <returns>This source, so that calls can be chained.</returns>
    public SubhuLookupSource<T> AddColumn(
        string title, int width, Func<T, object?> value, string? format = null, HorizontalAlignment alignment = HorizontalAlignment.Left)
    {
        ArgumentNullException.ThrowIfNull(title);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentNullException.ThrowIfNull(value);
        _columns.Add(new LookupColumn(title, width, alignment));
        _cells.Add(item => value(item) switch
        {
            null => string.Empty,
            IFormattable formattable => formattable.ToString(format, CultureInfo.CurrentCulture),
            var other => other.ToString() ?? string.Empty,
        });
        return this;
    }

    internal override IReadOnlyList<LookupColumn> Columns =>
        _columns.Count > 0 ? _columns : [new LookupColumn(string.Empty, 320, HorizontalAlignment.Left)];

    internal override async Task<IReadOnlyList<LookupRow>> SearchAsync(string query, int maximum, CancellationToken cancellationToken)
    {
        var items = await _search(query, maximum, cancellationToken);
        return [.. items.Take(maximum).Select(item => new LookupRow(item, _key(item), _text(item), GetCells(item)))];
    }

    private string[] GetCells(T item) => _cells.Count > 0 ? [.. _cells.Select(cell => cell(item))] : [_text(item)];

    private bool IsMatch(T item, string query) =>
        SubhuFilter.IsMatch(_text(item), query, SubhuFilterMode.Contains)
        || _cells.Exists(cell => SubhuFilter.IsMatch(cell(item), query, SubhuFilterMode.Contains));
}

internal sealed record LookupColumn(string Title, int Width, HorizontalAlignment Alignment);

internal sealed record LookupRow(object Item, object Key, string Text, string[] Cells)
{
    // Screen readers read this text for a row of the list.
    public override string ToString() => string.Join(", ", Cells.Where(cell => cell.Length > 0));
}
