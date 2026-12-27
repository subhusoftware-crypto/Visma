using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Subhu.UI.WinForms.Infrastructure;

namespace Subhu.UI.WinForms;

/// <summary>
/// A grid for long lists and for entering lines from the keyboard. Add <see cref="Columns"/>, then set <see cref="DataSource"/>. It
/// never changes the order of the application's own list.
/// </summary>
[ToolboxItem(true)]
[DefaultEvent(nameof(RowActivated))]
[Description("A data grid for long lists and for entering lines from the keyboard.")]
public class SubhuDataGrid : ContainerControl, ISubhuEditor
{
    private readonly GridView _view;
    private readonly GridTotalsBar _totals;
    private readonly List<object> _items = [];
    private readonly List<(SubhuGridColumn Column, bool IsDescending)> _sorts = [];
    private readonly Dictionary<object, Dictionary<SubhuGridColumn, GridCellError>> _errors = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<SubhuGridColumn, decimal?> _totalValues = [];

    private GridSource? _source;
    private object? _newItem;
    private object? _changedItem;
    private object? _lastCurrent;
    private bool _isRefreshNeeded;
    private bool _isRefreshQueued;
    private bool _isRowChosen;
    private bool _isApplyingWidths;
    private string _errorText = string.Empty;
    private string _requiredError = string.Empty;
    private string _shownError = string.Empty;

    /// <summary>Creates the grid.</summary>
    public SubhuDataGrid()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Columns = new GridColumnCollection(this);
        _view = new GridView(this);
        _totals = new GridTotalsBar(this, _view) { Visible = false };
        Padding = new Padding(1);
        Controls.Add(_view);
        Controls.Add(_totals);
        ThemeSubscription.Attach(this, ApplyTheme);
    }

    /// <summary>Raised when the user opens a row with Enter or a double click. Only when <see cref="AllowEditing"/> is off.</summary>
    [Category("Action")]
    [Description("Raised when the user opens a row with Enter or a double click.")]
    public event EventHandler<SubhuGridRowEventArgs>? RowActivated;

    /// <summary>Raised when <see cref="CurrentItem"/> changes.</summary>
    [Category("Property Changed")]
    [Description("Raised when another row becomes the current one.")]
    public event EventHandler? CurrentItemChanged;

    /// <summary>Raised after the user changed a cell. Calculate the other fields of the row here: the grid paints them again.</summary>
    [Category("Data")]
    [Description("Raised after the user changed a cell.")]
    public event EventHandler<SubhuGridCellEventArgs>? CellValueChanged;

    /// <summary>
    /// Raised when the user leaves a changed row, and for every row in <see cref="ValidateInput"/>. Call
    /// <see cref="SubhuGridValidatingEventArgs.SetError"/> for the cells that are wrong.
    /// </summary>
    [Category("Validation")]
    [Description("Raised when a row is checked.")]
    public event EventHandler<SubhuGridValidatingEventArgs>? ValidatingRow;

    /// <summary>Raised before the user removes a row. It can be canceled.</summary>
    [Category("Data")]
    [Description("Raised before the user removes a row.")]
    public event EventHandler<SubhuGridRowDeletingEventArgs>? RowDeleting;

    /// <summary>Raised after the user removed a row.</summary>
    [Category("Data")]
    [Description("Raised after the user removed a row.")]
    public event EventHandler<SubhuGridRowEventArgs>? RowDeleted;

    /// <inheritdoc/>
    [Browsable(false)]
    public event EventHandler? ActiveErrorChanged;

    /// <summary>The columns, in the order in which they are first shown.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Collection<SubhuGridColumn> Columns { get; }

    /// <summary>
    /// The rows: a list of objects, a <see cref="System.Data.DataTable"/> or a <see cref="System.Data.DataView"/>. Call
    /// <see cref="RefreshRows"/> after a change in a list that does not report changes, such as <see cref="List{T}"/>. Lists that
    /// do report them, such as <see cref="BindingList{T}"/>, must be changed on the UI thread.
    /// </summary>
    /// <exception cref="ArgumentException">It is not a list, or a column names a field that the rows do not have.</exception>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object? DataSource
    {
        get;
        set
        {
            var source = value is null ? null : new GridSource(value);
            try
            {
                ConnectColumns(source);
            }
            catch
            {
                source?.Dispose();
                ConnectColumns(_source);
                throw;
            }

            _view.DiscardEdit();
            _source?.Dispose();
            _source = source;
            field = value;
            (_newItem, _changedItem) = (null, null);
            _errors.Clear();
            if (source is not null)
            {
                source.Changed += OnSourceChanged;
            }

            Rebuild();
            _requiredError = string.Empty;
            UpdateActiveError();
        }
    }

    /// <summary>Whether the user can change cells.</summary>
    [DefaultValue(false)]
    [Category("Behavior")]
    [Description("Whether the user can change cells.")]
    public bool AllowEditing
    {
        get;
        set
        {
            field = value;
            _view.FinishEdit();
            UpdateSelectionMode();
            Rebuild();
        }
    }

    /// <summary>Whether the user can add rows on an empty line at the end. It needs <see cref="AllowEditing"/>.</summary>
    [DefaultValue(false)]
    [Category("Behavior")]
    [Description("Whether the user can add rows on an empty line at the end.")]
    public bool AllowNewRows
    {
        get;
        set
        {
            field = value;
            SyncRowCount();
        }
    }

    /// <summary>Whether Ctrl+Delete removes the current row.</summary>
    [DefaultValue(false)]
    [Category("Behavior")]
    [Description("Whether Ctrl+Delete removes the current row.")]
    public bool AllowDeletingRows { get; set; }

    /// <summary>Whether the user can select several rows.</summary>
    [DefaultValue(false)]
    [Category("Behavior")]
    [Description("Whether the user can select several rows.")]
    public bool MultiSelect
    {
        get;
        set
        {
            field = value;
            UpdateSelectionMode();
        }
    }

    /// <summary>Whether filters are shown under the titles. Ctrl+F goes to them.</summary>
    [DefaultValue(false)]
    [Category("Behavior")]
    [Description("Whether filters are shown under the titles.")]
    public bool ShowFilterRow
    {
        get;
        set
        {
            field = value;
            _view.ApplyTheme();
        }
    }

    /// <summary>Creates a row for a new line. Without it, the constructor without parameters is used, or the table creates it.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<object>? NewRowFactory
    {
        get;
        set
        {
            field = value;
            SyncRowCount();
        }
    }

    /// <summary>The number of rows that are shown, without the empty line for a new row.</summary>
    [Browsable(false)]
    public int RowCount
    {
        get
        {
            RefreshIfNeeded();
            return _items.Count;
        }
    }

    /// <summary>The current row, or <see langword="null"/>. For a table it is a <see cref="System.Data.DataRowView"/>.</summary>
    [Browsable(false)]
    public object? CurrentItem
    {
        get
        {
            RefreshIfNeeded();
            return ItemAt(_view.CurrentCellAddress.Y);
        }
    }

    /// <summary>The selected rows, in the order in which they are shown.</summary>
    [Browsable(false)]
    public IReadOnlyList<object> SelectedItems
    {
        get
        {
            RefreshIfNeeded();
            return _view.SelectionMode == DataGridViewSelectionMode.FullRowSelect
                ? [.. _view.SelectedRows.Cast<DataGridViewRow>().Select(row => row.Index).Order().Select(ItemAt).OfType<object>()]
                : CurrentItem is { } item ? [item] : [];
        }
    }

    /// <inheritdoc/>
    [DefaultValue("")]
    [Category("Validation")]
    [Description("The error shown on the grid. Leave empty when the rows are valid.")]
    [AllowNull]
    public string ErrorText
    {
        get => _errorText;
        set
        {
            _errorText = value ?? string.Empty;
            UpdateActiveError();
        }
    }

    /// <inheritdoc/>
    [Browsable(false)]
    public string ActiveError => _shownError;

    /// <summary>Whether <see cref="ValidateInput"/> reports a grid without rows.</summary>
    [DefaultValue(false)]
    [Category("Validation")]
    [Description("Whether a grid without rows is an error when the form is checked.")]
    public bool IsRequired { get; set; }

    /// <summary>The outline of the grid needs this space, so the property cannot be changed.</summary>
    [Browsable(false)]
    [EditorBrowsable(EditorBrowsableState.Never)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public new Padding Padding
    {
        get => base.Padding;
        private set => base.Padding = value;
    }

    /// <inheritdoc/>
    protected override Size DefaultSize => new(480, 240);

    internal bool IsRebuilding { get; private set; }

    internal bool HasFilter => Columns.Any(column => column.FilterText.Trim().Length > 0 && !column.HasWrongFilter);

    internal bool HasNewLine =>
        AllowEditing && AllowNewRows && Columns.Count > 0 && _source is { CanEditItems: true } source && source.CanAdd(NewRowFactory);

    /// <summary>Reads the list again, and applies the sorting and the filters.</summary>
    public void RefreshRows()
    {
        _view.FinishEdit();
        if (FinishRow())
        {
            Rebuild();
        }
    }

    /// <summary>Removes all filters.</summary>
    public void ClearFilters()
    {
        foreach (var column in Columns)
        {
            column.FilterText = string.Empty;
        }
    }

    /// <summary>Sorts the rows that are shown. The application's own list keeps its order.</summary>
    /// <param name="column">The column, or <see langword="null"/> for the order of the list.</param>
    /// <param name="descending">Whether the largest value comes first.</param>
    /// <param name="append">Whether the column only decides between rows that are equal so far.</param>
    public void SortBy(SubhuGridColumn? column, bool descending = false, bool append = false)
    {
        if (column is not null && column.Grid != this)
        {
            throw new ArgumentException("The column is not in this grid.", nameof(column));
        }

        if (!append || column is null)
        {
            _sorts.Clear();
        }

        if (column is not null)
        {
            var index = _sorts.FindIndex(sort => sort.Column == column);
            if (index >= 0)
            {
                _sorts[index] = (column, descending);
            }
            else
            {
                _sorts.Add((column, descending));
            }
        }

        RefreshRows();
    }

    /// <summary>Makes a row the current one and scrolls to it.</summary>
    /// <param name="item">The row.</param>
    /// <returns><see langword="false"/> when the row is not shown, or when the current row cannot be left.</returns>
    public bool SelectItem(object item)
    {
        ArgumentNullException.ThrowIfNull(item);
        RefreshIfNeeded();
        _isRowChosen = true;
        return IndexOf(item) is >= 0 and var row && FirstVisibleColumn() is >= 0 and var column && _view.GoTo(row, column);
    }

    /// <summary>Returns the total of the rows that are shown.</summary>
    /// <param name="column">A column with a <see cref="SubhuGridColumn.Total"/>.</param>
    /// <returns>The total, or <see langword="null"/> when there is no value.</returns>
    public decimal? GetTotal(SubhuGridColumn column)
    {
        ArgumentNullException.ThrowIfNull(column);
        RefreshIfNeeded();
        if (!_totalValues.TryGetValue(column, out var total))
        {
            total = Calculate(column);
            _totalValues[column] = total;
        }

        return total;
    }

    /// <summary>Checks all rows, also those that a filter hides, and goes to the first wrong cell.</summary>
    /// <returns><see langword="true"/> when no cell is wrong.</returns>
    public bool ValidateInput()
    {
        RefreshIfNeeded();
        _view.FinishEdit();
        var isFinished = FinishRow();
        if (_source is { } source && (ValidatingRow is not null || Columns.Any(column => column.IsRequired)))
        {
            foreach (var item in source.Items.ToArray())
            {
                ValidateRow(item);
            }
        }

        _requiredError = IsRequired && _source?.Items.Any() != true ? SubhuText.Get(SubhuTextKey.IncompleteInput) : string.Empty;
        UpdateActiveError();
        if (_errors.Count > 0)
        {
            GoToFirstError();
        }

        _view.Invalidate();
        return isFinished && ActiveError.Length == 0;
    }

    internal object? ItemAt(int row) => row >= 0 && row < _items.Count ? _items[row] : null;

    internal GridCellError? ErrorAt(object item, SubhuGridColumn column) =>
        _errors.Count > 0 && _errors.TryGetValue(GridSource.IdentityOf(item), out var cells) && cells.TryGetValue(column, out var error) ? error : null;

    internal string GetCellText(int row, int column)
    {
        if (ItemAt(row) is { } item)
        {
            return ErrorAt(item, Columns[column])?.Text ?? Columns[column].GetText(item);
        }

        return HasNewLine && row == _items.Count && column == FirstVisibleColumn() ? SubhuText.Get(SubhuTextKey.NewLine) : string.Empty;
    }

    internal bool CanEdit(int column) =>
        AllowEditing && Enabled && column >= 0 && column < Columns.Count && Columns[column].CanWrite && _source is { CanEditItems: true };

    internal (int Position, bool IsDescending)? SortOf(SubhuGridColumn column)
    {
        var index = _sorts.FindIndex(sort => sort.Column == column);
        return index < 0 ? null : (_sorts.Count > 1 ? index + 1 : 0, _sorts[index].IsDescending);
    }

    internal void ToggleSort(SubhuGridColumn column, bool append) =>
        SortBy(column, SortOf(column) is { IsDescending: false }, append);

    internal string GetTotalText(SubhuGridColumn column)
    {
        if (column.Total == SubhuGridTotal.None || GetTotal(column) is not { } value)
        {
            return string.Empty;
        }

        return column.Total switch
        {
            SubhuGridTotal.Count => SubhuText.Format(SubhuTextKey.TotalCount, value.ToString("N0", CultureInfo.CurrentCulture)),
            SubhuGridTotal.Average => SubhuText.Format(SubhuTextKey.TotalAverage, column.FormatTotal(value)),
            SubhuGridTotal.Minimum => SubhuText.Format(SubhuTextKey.TotalMinimum, column.FormatTotal(value)),
            SubhuGridTotal.Maximum => SubhuText.Format(SubhuTextKey.TotalMaximum, column.FormatTotal(value)),
            _ => column.FormatTotal(value),
        };
    }

    internal bool ActivateRow()
    {
        if (CurrentItem is not { } item || RowActivated is not { } handler)
        {
            return false;
        }

        handler(this, new SubhuGridRowEventArgs(item));
        return true;
    }

    /// <summary>Reads what the user typed. A wrong value stays in the cell with its error.</summary>
    internal void ReadEditor(Control editor, int row, int columnIndex)
    {
        var column = Columns[columnIndex];
        var error = column.ReadEditor(editor, out var input);
        if (row >= _items.Count && editor.Text.Trim().Length == 0)
        {
            return;
        }

        var item = GetOrAddItem(row);
        if (error is null)
        {
            Write(item, column, input, editor.Text);
        }
        else
        {
            SetError(item, column, new GridCellError(error, editor.Text));
        }
    }

    internal void ToggleCheck(int row, int columnIndex)
    {
        if (CanEdit(columnIndex) && row >= 0 && Columns[columnIndex] is SubhuGridCheckColumn column)
        {
            var item = GetOrAddItem(row);
            Write(item, column, new GridInput(!column.IsChecked(item)), typed: null);
            SyncRowCount();
        }
    }

    internal void ClearCell(int row, int columnIndex)
    {
        if (ItemAt(row) is { } item)
        {
            var column = Columns[columnIndex];
            Write(item, column, new GridInput(column is SubhuGridCheckColumn ? false : null), string.Empty);
        }
    }

    internal bool DeleteCurrentRow()
    {
        if (!AllowDeletingRows || _source is not { } source)
        {
            return false;
        }

        _view.DiscardEdit();
        var row = _view.CurrentCellAddress.Y;
        if (ItemAt(row) is not { } item)
        {
            return true;
        }

        var deleting = new SubhuGridRowDeletingEventArgs(item);
        RowDeleting?.Invoke(this, deleting);
        if (deleting.Cancel || (deleting.AskUser && SubhuDialog.Show(
            FindForm(), SubhuText.Get(SubhuTextKey.DeleteLineQuestion), SubhuText.Get(SubhuTextKey.DeleteLine), SubhuSeverity.Warning,
            SubhuDialogButtons.YesNo, DialogResult.No) != DialogResult.Yes))
        {
            return true;
        }

        Remove(source, item);
        RowDeleted?.Invoke(this, new SubhuGridRowEventArgs(item));
        return true;
    }

    /// <summary>Removes a new line that the user has not left yet.</summary>
    internal bool CancelNewRow()
    {
        if (_newItem is not { } item || _source is null || !ReferenceEquals(ItemAt(_view.CurrentCellAddress.Y), item))
        {
            return false;
        }

        Remove(_source, item);
        return true;
    }

    /// <summary>Completes and checks the row that the user leaves. Only a new row that the table refuses keeps the user there.</summary>
    internal bool FinishRow()
    {
        if (_changedItem is { } changed)
        {
            _changedItem = null;
            ValidateRow(changed);
            UpdateActiveError();
        }

        if (_newItem is { } added && _source is not null)
        {
            try
            {
                _source.EndNew(added);
            }
            catch (Exception exception) when (exception is System.Data.DataException or ArgumentException or InvalidOperationException)
            {
                var index = Math.Max(0, _view.CurrentCellAddress.X);
                SetError(added, Columns[index], new GridCellError(exception.Message, Text: null));
                _changedItem = added;
                return false;
            }

            _newItem = null;
        }

        return true;
    }

    internal void SyncRowCount()
    {
        var count = Columns.Count == 0 ? 0 : _items.Count + (HasNewLine ? 1 : 0);
        if (_view.RowCount == count)
        {
            return;
        }

        // Rows are taken away one by one, so for many of them it is quicker to start again.
        if (count == 0 || _view.RowCount - count > 500)
        {
            _view.Rows.Clear();
        }

        if (count > 0)
        {
            _view.RowCount = count;
        }
    }

    /// <summary>Applies a new row height, which the native grid only uses for new rows.</summary>
    internal void RecreateRows()
    {
        if (_view.RowCount > 0)
        {
            Rebuild(isRecreating: true);
        }
    }

    internal void OnEditEnded()
    {
        if (_isRefreshNeeded)
        {
            RequestRefresh();
        }
    }

    internal void OnCurrentChanged()
    {
        if (!IsRebuilding && !ReferenceEquals(_lastCurrent, ItemAt(_view.CurrentCellAddress.Y)))
        {
            _lastCurrent = ItemAt(_view.CurrentCellAddress.Y);
            CurrentItemChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    internal void OnFilterChanged(SubhuGridColumn column)
    {
        RefreshRows();
        _view.LayoutFilters();
    }

    internal void OnColumnChanged(SubhuGridColumn column)
    {
        var row = _view.CurrentCellAddress.Y;
        _isApplyingWidths = true;
        _view.ApplyColumn(column);
        _isApplyingWidths = false;
        if (row >= 0 && _view.CurrentCellAddress.Y < 0 && FirstVisibleColumn() is >= 0 and var visible)
        {
            // The current cell was in a column that is now hidden.
            _view.GoTo(row, visible);
        }

        _totalValues.Remove(column);
        UpdateTotals();
        _view.LayoutFilters();
        _view.Invalidate();
    }

    internal void OnNativeWidthChanged(int index, int width)
    {
        if (!_isApplyingWidths && index < Columns.Count && !Columns[index].FillsSpace && width >= 20)
        {
            Columns[index].Width = width;
        }
    }

    internal void OnColumnsMoved() => _totals?.Invalidate();

    internal void OnColumnAdded(SubhuGridColumn column, int index)
    {
        if (column.Grid is not null)
        {
            throw new InvalidOperationException("The column is already in a grid.");
        }

        column.Connect(_source?.Fields);
        column.Grid = this;
        var native = new DataGridViewColumn(new GridCell()) { SortMode = DataGridViewColumnSortMode.Programmatic };
        _view.Columns.Insert(index, native);
        column.Native = native;
        OnColumnChanged(column);
        Rebuild();
    }

    internal void OnColumnRemoving(SubhuGridColumn column)
    {
        _view.DiscardEdit();
        _sorts.RemoveAll(sort => sort.Column == column);
        foreach (var cells in _errors.Values)
        {
            cells.Remove(column);
        }

        _view.ForgetFilter(column);
        var native = column.Native!;
        (column.Grid, column.Native) = (null, null);
        _view.Columns.Remove(native);
    }

    internal void OnColumnsRemoved()
    {
        Rebuild();
        UpdateTotals();
    }

    /// <summary>Raises <see cref="CellValueChanged"/>.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnCellValueChanged(SubhuGridCellEventArgs e) => CellValueChanged?.Invoke(this, e);

    /// <summary>Raises <see cref="ValidatingRow"/>.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnValidatingRow(SubhuGridValidatingEventArgs e) => ValidatingRow?.Invoke(this, e);

    /// <inheritdoc/>
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        _isRefreshQueued = false;
        RefreshIfNeeded();
        UpdateAccessibility();
    }

    /// <inheritdoc/>
    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        _view.Focus();
    }

    /// <inheritdoc/>
    protected override void OnEnter(EventArgs e)
    {
        base.OnEnter(e);
        UpdateAccessibility();
        Invalidate();
    }

    /// <inheritdoc/>
    protected override void OnLeave(EventArgs e)
    {
        base.OnLeave(e);
        Invalidate();
    }

    /// <inheritdoc/>
    protected override void OnPaint(PaintEventArgs e)
    {
        using var pen = new Pen(ActiveError.Length > 0 ? ThemeColors.Error : ContainsFocus ? ThemeColors.Accent : ThemeColors.BorderStrong);
        e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        base.OnPaint(e);
    }

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _source?.Dispose();
            _source = null;
        }

        base.Dispose(disposing);
    }

    private void ApplyTheme()
    {
        _isApplyingWidths = true;
        _view.ApplyTheme();
        _isApplyingWidths = false;
        _totals.Height = _view.RowTemplate.Height + LogicalToDeviceUnits(2);
        Invalidate(invalidateChildren: true);
    }

    private void UpdateSelectionMode()
    {
        // While lines are entered, the arrow keys go from cell to cell.
        _view.SelectionMode = AllowEditing && !MultiSelect ? DataGridViewSelectionMode.CellSelect : DataGridViewSelectionMode.FullRowSelect;
        _view.MultiSelect = MultiSelect;
        _view.Invalidate();
    }

    private void ConnectColumns(GridSource? source)
    {
        foreach (var column in Columns)
        {
            column.Connect(source?.Fields);
        }
    }

    private void OnSourceChanged(object? sender, ListChangedEventArgs e)
    {
        if (e.ListChangedType == ListChangedType.ItemChanged)
        {
            // The row stays at its place, also when it is sorted by the value that changed.
            _totalValues.Clear();
            _totals.Invalidate();
            _view.Invalidate();
            return;
        }

        RequestRefresh();
    }

    /// <summary>Refreshes once after many changes, and not while the user is typing in a cell.</summary>
    private void RequestRefresh()
    {
        _isRefreshNeeded = true;
        if (!_isRefreshQueued && IsHandleCreated)
        {
            _isRefreshQueued = true;
            BeginInvoke(() =>
            {
                _isRefreshQueued = false;
                RefreshIfNeeded();
            });
        }
    }

    private void RefreshIfNeeded()
    {
        if (_isRefreshNeeded && !_view.IsCurrentCellInEditMode && !IsDisposed)
        {
            Rebuild();
        }
    }

    private void Rebuild(bool isRecreating = false)
    {
        if (IsRebuilding)
        {
            return;
        }

        IsRebuilding = true;
        try
        {
            _isRefreshNeeded = false;
            var address = _view.CurrentCellAddress;
            var filter = _view.FocusedFilter;

            // Before the grid is shown, nobody has chosen the current row, so a sorted list starts at its first row.
            var isFirstRow = !IsHandleCreated && !_isRowChosen;
            var current = isFirstRow ? null : ItemAt(address.Y);
            var identity = current is null ? null : GridSource.IdentityOf(current);
            _items.Clear();
            _items.AddRange(Sort(Filter(_source?.Items ?? [])));
            _totalValues.Clear();
            ForgetLostRows();

            if (isRecreating)
            {
                _view.Rows.Clear();
            }

            SyncRowCount();
            var row = identity is null ? -1 : _items.FindIndex(item => ReferenceEquals(GridSource.IdentityOf(item), identity));
            row = row >= 0 ? row : Math.Min(isFirstRow ? 0 : Math.Max(0, address.Y), _view.RowCount - 1);
            var column = address.X >= 0 && address.X < Columns.Count && Columns[address.X].IsVisible ? address.X : FirstVisibleColumn();
            if (row >= 0 && column >= 0 && _view.CurrentCellAddress != new Point(column, row))
            {
                _view.GoTo(row, column);
            }

            if (filter is { ContainsFocus: false })
            {
                filter.Focus();
            }
        }
        finally
        {
            IsRebuilding = false;
        }

        _view.Invalidate();
        _totals.Invalidate();
        OnCurrentChanged();
    }

    private IEnumerable<object> Filter(IEnumerable<object> items)
    {
        Func<object, bool>[] filters = [.. Columns.Where(column => column.FilterText.Trim().Length > 0)
            .Select(column => column.CreateFilter(column.FilterText.Trim())).OfType<Func<object, bool>>()];

        // A new line stays until the user has left it.
        return filters.Length == 0 ? items : items.Where(item => ReferenceEquals(item, _newItem) || Array.TrueForAll(filters, filter => filter(item)));
    }

    private object[] Sort(IEnumerable<object> source)
    {
        object[] items = [.. source];
        if (_sorts.Count == 0)
        {
            return items;
        }

        // Each value is read once, because reading takes longer than comparing.
        var keys = _sorts.ConvertAll(sort => Array.ConvertAll(items, sort.Column.GetSortKey));
        var compare = CultureInfo.CurrentCulture.CompareInfo;
        int[] order = [.. Enumerable.Range(0, items.Length)];
        Array.Sort(order, (left, right) =>
        {
            for (var index = 0; index < keys.Count; index++)
            {
                var (a, b) = (keys[index][left], keys[index][right]);
                var result = a is string x && b is string y ? compare.Compare(x, y, CompareOptions.IgnoreCase)
                    : a is null ? (b is null ? 0 : -1) : b is null ? 1 : a.CompareTo(b);
                if (result != 0)
                {
                    return _sorts[index].IsDescending ? -result : result;
                }
            }

            // Equal rows keep the order of the list.
            return left.CompareTo(right);
        });
        return Array.ConvertAll(order, index => items[index]);
    }

    private void ForgetLostRows()
    {
        if (_errors.Count > 0)
        {
            var rows = new HashSet<object>((_source?.Items ?? []).Select(GridSource.IdentityOf), ReferenceEqualityComparer.Instance);
            foreach (var row in _errors.Keys.Where(row => !rows.Contains(row)).ToArray())
            {
                _errors.Remove(row);
            }

            UpdateActiveError();
        }
    }

    private object GetOrAddItem(int row)
    {
        if (ItemAt(row) is { } item)
        {
            return item;
        }

        // The line for the next new row is added when the editor is closed.
        var added = _source!.Add(NewRowFactory);
        _items.Add(added);
        (_newItem, _lastCurrent) = (added, added);
        CurrentItemChanged?.Invoke(this, EventArgs.Empty);
        return added;
    }

    private void Write(object item, SubhuGridColumn column, GridInput input, string? typed)
    {
        var old = column.GetValue(item);
        try
        {
            _source!.Write(() =>
            {
                column.SetValue(item, input);
                return 0;
            });
        }
        catch (Exception exception) when (exception is not (OutOfMemoryException or NullReferenceException))
        {
            // The row refuses the value, for example a property that throws or a rule of the table.
            SetError(item, column, new GridCellError((exception.InnerException ?? exception).Message, typed));
            return;
        }

        SetError(item, column, error: null);
        _changedItem = item;
        if (input.PickedItem is not null || !Equals(old, column.GetValue(item)))
        {
            OnCellValueChanged(new SubhuGridCellEventArgs(item, column, old, input.PickedItem));
        }

        _totalValues.Clear();
        _totals.Invalidate();
        _view.Invalidate();
    }

    private void Remove(GridSource source, object item)
    {
        var row = IndexOf(item);
        source.Remove(item, isNew: ReferenceEquals(item, _newItem));
        if (ReferenceEquals(item, _newItem))
        {
            _newItem = null;
        }

        _changedItem = null;
        _errors.Remove(GridSource.IdentityOf(item));
        IsRebuilding = true;
        try
        {
            _items.RemoveAt(row);
            SyncRowCount();
        }
        finally
        {
            IsRebuilding = false;
        }

        _totalValues.Clear();
        _totals.Invalidate();
        _view.Invalidate();
        UpdateActiveError();
        OnCurrentChanged();
    }

    private void ValidateRow(object item)
    {
        // An error of a typed text stays until the user corrects the cell.
        var key = GridSource.IdentityOf(item);
        if (_errors.TryGetValue(key, out var cells))
        {
            foreach (var column in cells.Where(cell => cell.Value.Text is null).Select(cell => cell.Key).ToArray())
            {
                cells.Remove(column);
            }
        }

        var args = new SubhuGridValidatingEventArgs(item);
        foreach (var column in Columns.Where(column => column.IsRequired && column.IsEmpty(item)))
        {
            args.SetError(column, SubhuText.Get(SubhuTextKey.IncompleteInput));
        }

        OnValidatingRow(args);
        foreach (var (column, message) in args.Errors)
        {
            cells ??= _errors[key] = [];
            cells.TryAdd(column, new GridCellError(message, Text: null));
        }

        if (cells is { Count: 0 })
        {
            _errors.Remove(key);
        }
        else if (cells is not null)
        {
            _errors[key] = cells;
        }
    }

    private void SetError(object item, SubhuGridColumn column, GridCellError? error)
    {
        var key = GridSource.IdentityOf(item);
        if (error is not null)
        {
            if (!_errors.TryGetValue(key, out var cells))
            {
                _errors[key] = cells = [];
            }

            cells[column] = error;
            _view.Announce(error.Message);
        }
        else if (_errors.TryGetValue(key, out var cells) && cells.Remove(column) && cells.Count == 0)
        {
            _errors.Remove(key);
        }

        _requiredError = string.Empty;
        UpdateActiveError();
        _view.Invalidate();
    }

    private void GoToFirstError()
    {
        if (!_items.Exists(HasError))
        {
            ClearFilters();
        }

        var row = _items.FindIndex(HasError);
        if (row >= 0)
        {
            var cells = _errors[GridSource.IdentityOf(_items[row])];
            var column = Columns.FirstOrDefault(cells.ContainsKey);
            if (column is not null)
            {
                column.IsVisible = true;
                _view.GoTo(row, Columns.IndexOf(column));
            }
        }

        UpdateActiveError();
    }

    private bool HasError(object item) => _errors.ContainsKey(GridSource.IdentityOf(item));

    private void UpdateActiveError()
    {
        var text = _requiredError.Length > 0 ? _requiredError : _errorText;
        if (_errors.Count > 0)
        {
            var row = Math.Max(0, _items.FindIndex(HasError));
            var cells = _items.Count > row && HasError(_items[row]) ? _errors[GridSource.IdentityOf(_items[row])] : _errors.Values.First();
            if (Columns.FirstOrDefault(cells.ContainsKey) is { } column)
            {
                text = SubhuText.Format(SubhuTextKey.LineError, row + 1, column.Title, cells[column].Message);
            }
        }

        if (_shownError != text)
        {
            _shownError = text;
            UpdateAccessibility();
            Invalidate();
            ActiveErrorChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private void UpdateAccessibility()
    {
        // As in the editors: screen readers cannot find the label before the outer control by themselves.
        _view.AccessibleName = AccessibleName
            ?? (Parent?.GetNextControl(this, forward: false) as Label)?.Text.Replace("&", string.Empty, StringComparison.Ordinal);
        _view.AccessibleDescription = _shownError.Length > 0 ? _shownError : AccessibleDescription;
    }

    private void UpdateTotals()
    {
        _totals.Visible = Columns.Any(column => column.Total != SubhuGridTotal.None);
        _totals.Invalidate();
    }

    private decimal? Calculate(SubhuGridColumn column)
    {
        if (column.Total == SubhuGridTotal.Count)
        {
            return _items.Count;
        }

        decimal sum = 0;
        decimal? smallest = null;
        decimal? largest = null;
        var count = 0;
        try
        {
            foreach (var item in _items)
            {
                if (column.GetNumber(item) is { } number)
                {
                    sum += number;
                    count++;
                    smallest = smallest < number ? smallest : number;
                    largest = largest > number ? largest : number;
                }
            }
        }
        catch (OverflowException)
        {
            return null;
        }

        return column.Total switch
        {
            SubhuGridTotal.Sum => sum,
            SubhuGridTotal.Average => count > 0 ? sum / count : null,
            SubhuGridTotal.Minimum => smallest,
            SubhuGridTotal.Maximum => largest,
            _ => null,
        };
    }

    private int IndexOf(object item) =>
        _items.FindIndex(candidate => ReferenceEquals(GridSource.IdentityOf(candidate), GridSource.IdentityOf(item)));

    private int FirstVisibleColumn() => _view.Columns.GetFirstColumn(DataGridViewElementStates.Visible)?.Index ?? -1;
}

/// <summary>What is wrong with a cell.</summary>
/// <param name="Message">The message.</param>
/// <param name="Text">The typed text that could not be used, or <see langword="null"/> when the value itself is in the row.</param>
internal sealed record GridCellError(string Message, string? Text);

/// <summary>Tells the grid about added and removed columns.</summary>
internal sealed class GridColumnCollection(SubhuDataGrid grid) : Collection<SubhuGridColumn>
{
    protected override void InsertItem(int index, SubhuGridColumn item)
    {
        ArgumentNullException.ThrowIfNull(item);
        base.InsertItem(index, item);
        try
        {
            grid.OnColumnAdded(item, index);
        }
        catch
        {
            base.RemoveItem(index);
            throw;
        }
    }

    protected override void RemoveItem(int index)
    {
        grid.OnColumnRemoving(this[index]);
        base.RemoveItem(index);
        grid.OnColumnsRemoved();
    }

    protected override void SetItem(int index, SubhuGridColumn item)
    {
        RemoveItem(index);
        InsertItem(index, item);
    }

    protected override void ClearItems()
    {
        while (Count > 0)
        {
            RemoveItem(Count - 1);
        }
    }
}
