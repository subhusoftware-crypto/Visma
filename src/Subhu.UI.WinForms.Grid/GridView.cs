using System.ComponentModel;
using Subhu.UI.WinForms.Infrastructure;

namespace Subhu.UI.WinForms;

/// <summary>The native grid in virtual mode. It scrolls, selects and hosts the editor; the rows belong to <see cref="SubhuDataGrid"/>.</summary>
[ToolboxItem(false)]
internal sealed class GridView : DataGridView
{
    private const int FilterDelay = 200;

    private readonly SubhuDataGrid _grid;
    private readonly Dictionary<SubhuGridColumn, Control> _filters = [];
    private readonly System.Windows.Forms.Timer _filterTimer = new() { Interval = FilterDelay };
    private bool _isDiscarding;
    private bool _isUpdatingFilters;
    private bool _wasCurrent;
    private int _titleHeight;
    private Rectangle[] _paintedColumns = [];

    public GridView(SubhuDataGrid grid)
    {
        _grid = grid;
        DoubleBuffered = true;
        VirtualMode = true;
        AutoGenerateColumns = false;
        AllowUserToAddRows = false;
        AllowUserToDeleteRows = false;
        AllowUserToResizeRows = false;
        AllowUserToOrderColumns = true;
        RowHeadersVisible = false;
        BorderStyle = BorderStyle.None;
        EditMode = DataGridViewEditMode.EditProgrammatically;
        ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        MultiSelect = false;
        Dock = DockStyle.Fill;
        SubhuUI.SetKeyboardNavigation(this, enabled: false);
        foreach (var bar in Controls.OfType<ScrollBar>())
        {
            bar.HandleCreated += (_, _) => NativeMethods.SetDarkScrollBar(bar, UsesDarkScrollBars);
        }

        _filterTimer.Tick += (_, _) => ApplyFilters();
    }

    /// <summary>The filter that has the focus. The native grid takes the focus when its current cell changes.</summary>
    public Control? FocusedFilter => _filters.Values.FirstOrDefault(filter => filter.ContainsFocus);

    private static bool UsesDarkScrollBars => SubhuTheme.Palette.IsDark && !SystemInformation.HighContrast;

    /// <summary>Goes to a cell. It returns <see langword="false"/> when the current row cannot be left.</summary>
    public bool GoTo(int row, int column)
    {
        try
        {
            CurrentCell = this[column, row];
            return CurrentCellAddress == new Point(column, row);
        }
        catch (InvalidOperationException)
        {
            // The native grid throws when the check of the row was not successful.
            return false;
        }
    }

    /// <summary>Goes to the next cell that can be changed, and out of the grid after the last one.</summary>
    public void MoveToNextCell(bool forward)
    {
        var (column, row) = (CurrentCellAddress.X, CurrentCellAddress.Y);
        if (row < 0 || !FinishEdit())
        {
            LeaveGrid(forward);
            return;
        }

        int[] columns = [.. Columns.Cast<DataGridViewColumn>()
            .Where(candidate => candidate.Visible && _grid.Columns[candidate.Index].CanWrite)
            .OrderBy(candidate => candidate.DisplayIndex).Select(candidate => candidate.Index)];
        var place = Columns[column].DisplayIndex;
        var isEmptyNewLine = _grid.ItemAt(row) is null;
        var next = Array.FindIndex(columns, index => Columns[index].DisplayIndex > place);
        var previous = Array.FindLastIndex(columns, index => Columns[index].DisplayIndex < place);
        if (columns.Length == 0 || (forward && isEmptyNewLine))
        {
            LeaveGrid(forward);
        }
        else if (forward ? next >= 0 : previous >= 0)
        {
            GoTo(row, columns[forward ? next : previous]);
        }
        else if (forward ? row + 1 < RowCount : row > 0)
        {
            GoTo(forward ? row + 1 : row - 1, columns[forward ? 0 : ^1]);
        }
        else
        {
            LeaveGrid(forward);
        }
    }

    /// <summary>Reads the open editor. A wrong value stays in the cell with its error, so this is not refused.</summary>
    public bool FinishEdit()
    {
        var isDone = !IsCurrentCellInEditMode || EndEdit();
        _grid.SyncRowCount();
        return isDone;
    }

    /// <summary>Closes the editor without reading it.</summary>
    public void DiscardEdit()
    {
        _isDiscarding = true;
        try
        {
            EndEdit();
        }
        finally
        {
            _isDiscarding = false;
        }
    }

    public void LoadEditor(GridEditorHost host, int row, int column)
    {
        var item = _grid.ItemAt(row);
        host.Load(_grid.Columns[column], item, item is null ? null : _grid.ErrorAt(item, _grid.Columns[column])?.Text);
    }

    public void ApplyTheme()
    {
        BackgroundColor = ThemeColors.Surface;
        GridColor = ThemeColors.Border;
        DefaultCellStyle.BackColor = ThemeColors.Surface;
        DefaultCellStyle.ForeColor = ThemeColors.Text;
        var editor = Math.Max(LogicalToDeviceUnits(SubhuTheme.Metrics.ControlHeight), Font.Height + LogicalToDeviceUnits(8));
        _titleHeight = editor;
        ColumnHeadersHeight = editor + (_grid.ShowFilterRow ? editor + LogicalToDeviceUnits(4) : 0);
        if (RowTemplate.Height != editor + 1)
        {
            RowTemplate.Height = editor + 1;
            _grid.RecreateRows();
        }

        foreach (var column in _grid.Columns)
        {
            ApplyColumn(column);
        }

        foreach (var bar in Controls.OfType<ScrollBar>().Where(bar => bar.IsHandleCreated))
        {
            NativeMethods.SetDarkScrollBar(bar, UsesDarkScrollBars);
        }

        LayoutFilters();
        Invalidate();
    }

    public void ApplyColumn(SubhuGridColumn column)
    {
        if (column.Native is not { } native)
        {
            return;
        }

        native.HeaderText = column.Title;
        native.Visible = column.IsVisible;
        var width = LogicalToDeviceUnits(column.Width);
        native.AutoSizeMode = column.FillsSpace ? DataGridViewAutoSizeColumnMode.Fill : DataGridViewAutoSizeColumnMode.None;
        native.MinimumWidth = column.FillsSpace ? width : LogicalToDeviceUnits(20);
        if (!column.FillsSpace)
        {
            native.Width = width;
        }
    }

    public void ForgetFilter(SubhuGridColumn column)
    {
        if (_filters.Remove(column, out var filter))
        {
            filter.Dispose();
        }
    }

    /// <summary>Puts the filter editors in the lower part of the titles, and shows the filters that code has set.</summary>
    public void LayoutFilters()
    {
        if (_isUpdatingFilters || !IsHandleCreated)
        {
            return;
        }

        _isUpdatingFilters = true;
        try
        {
            foreach (var column in _grid.Columns)
            {
                var area = _grid.ShowFilterRow && column is { CanFilter: true, IsVisible: true, Native: { } native }
                    ? GetColumnDisplayRectangle(native.Index, cutOverflow: true) : Rectangle.Empty;
                if (area.Width < LogicalToDeviceUnits(24))
                {
                    if (_filters.TryGetValue(column, out var unused))
                    {
                        unused.Visible = false;
                    }

                    continue;
                }

                var filter = GetFilter(column);
                var gap = LogicalToDeviceUnits(2);
                if (filter is SubhuCheckBox check)
                {
                    var size = check.GetPreferredSize(Size.Empty);
                    check.SetBounds(area.X + Math.Max(0, (area.Width - size.Width) / 2), _titleHeight + gap + (_titleHeight - size.Height) / 2, size.Width, size.Height);
                    check.CheckState = bool.TryParse(column.FilterText, out var wanted)
                        ? wanted ? CheckState.Checked : CheckState.Unchecked : CheckState.Indeterminate;
                }
                else
                {
                    filter.SetBounds(area.X + gap, _titleHeight + gap, area.Width - 2 * gap, _titleHeight);
                    if (!_filterTimer.Enabled && filter.Text != column.FilterText)
                    {
                        filter.Text = column.FilterText;
                    }

                    ((ISubhuEditor)filter).ErrorText = column.HasWrongFilter ? SubhuText.Get(SubhuTextKey.InvalidFilter) : string.Empty;
                }

                filter.AccessibleName = SubhuText.Format(SubhuTextKey.Filter, column.Title);
                filter.Visible = true;
            }
        }
        finally
        {
            _isUpdatingFilters = false;
        }
    }

    protected override bool IsInputChar(char charCode) => !IsCurrentCellInEditMode || base.IsInputChar(charCode);

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (FocusedFilter is not null)
        {
            return ProcessFilterKey(keyData) || base.ProcessCmdKey(ref msg, keyData);
        }

        var isEditing = IsCurrentCellInEditMode;
        if (isEditing && EditingControl is GridEditorHost host && host.KeepsKey(keyData))
        {
            return base.ProcessCmdKey(ref msg, keyData);
        }

        switch (keyData)
        {
            case Keys.Enter when !_grid.AllowEditing && _grid.ActivateRow():
                return true;
            case Keys.Enter or Keys.Tab or (Keys.Shift | Keys.Enter) or (Keys.Shift | Keys.Tab):
                var forward = !keyData.HasFlag(Keys.Shift);
                if (_grid.AllowEditing)
                {
                    MoveToNextCell(forward);
                }
                else
                {
                    LeaveGrid(forward);
                }

                return true;
            case Keys.Escape when isEditing:
                DiscardEdit();
                return true;
            case Keys.Escape when _grid.CancelNewRow():
                return true;
            case Keys.Up or Keys.Down when isEditing:
                FinishEdit();
                if (CurrentCellAddress.Y + (keyData == Keys.Down ? 1 : -1) is >= 0 and var row && row < RowCount)
                {
                    GoTo(row, CurrentCellAddress.X);
                }

                return true;
            case Keys.F2 when !isEditing:
                StartEdit();
                return true;
            case Keys.F1 or Keys.F4 or (Keys.Alt | Keys.Down) when !isEditing && StartEdit():
                OpenEditor(keyData);
                return true;
            case Keys.Space when !isEditing && CurrentColumn is SubhuGridCheckColumn:
                _grid.ToggleCheck(CurrentCellAddress.Y, CurrentCellAddress.X);
                return true;
            case Keys.Delete when !isEditing && _grid.CanEdit(CurrentCellAddress.X):
                _grid.ClearCell(CurrentCellAddress.Y, CurrentCellAddress.X);
                return true;
            case Keys.Control | Keys.Delete:
                return _grid.DeleteCurrentRow() || base.ProcessCmdKey(ref msg, keyData);
            case Keys.Control | Keys.F when _grid.ShowFilterRow && FocusFilter():
                return true;
            default:
                return base.ProcessCmdKey(ref msg, keyData);
        }
    }

    protected override void OnKeyPress(KeyPressEventArgs e)
    {
        base.OnKeyPress(e);
        if (!e.Handled && Focused && !char.IsControl(e.KeyChar) && StartEdit() && EditingControl is GridEditorHost host)
        {
            host.StartWith(e.KeyChar);
            e.Handled = true;
        }
    }

    protected override void OnCellBeginEdit(DataGridViewCellCancelEventArgs e)
    {
        e.Cancel = !_grid.CanEdit(e.ColumnIndex) || _grid.Columns[e.ColumnIndex] is SubhuGridCheckColumn;
        base.OnCellBeginEdit(e);
    }

    protected override void OnCellEndEdit(DataGridViewCellEventArgs e)
    {
        base.OnCellEndEdit(e);
        _grid.OnEditEnded();
    }

    protected override void OnCellValueNeeded(DataGridViewCellValueEventArgs e) => e.Value = _grid.GetCellText(e.RowIndex, e.ColumnIndex);

    protected override void OnCellValuePushed(DataGridViewCellValueEventArgs e)
    {
        if (!_isDiscarding && EditingControl is GridEditorHost { Editor: { } editor })
        {
            _grid.ReadEditor(editor, e.RowIndex, e.ColumnIndex);
        }
    }

    protected override void OnRowValidating(DataGridViewCellCancelEventArgs e)
    {
        base.OnRowValidating(e);
        if (!_grid.IsRebuilding && !_grid.FinishRow())
        {
            e.Cancel = true;
        }
    }

    protected override void OnDataError(bool displayErrorDialogIfNoHandler, DataGridViewDataErrorEventArgs e) => e.ThrowException = true;

    protected override void OnCurrentCellChanged(EventArgs e)
    {
        base.OnCurrentCellChanged(e);
        _grid.OnCurrentChanged();
    }

    protected override void OnCellMouseDown(DataGridViewCellMouseEventArgs e)
    {
        _wasCurrent = CurrentCellAddress == new Point(e.ColumnIndex, e.RowIndex) && Focused;
        base.OnCellMouseDown(e);
    }

    protected override void OnCellMouseClick(DataGridViewCellMouseEventArgs e)
    {
        base.OnCellMouseClick(e);
        if (e.RowIndex < 0 || e.ColumnIndex < 0 || e.Button != MouseButtons.Left || CurrentCellAddress != new Point(e.ColumnIndex, e.RowIndex))
        {
            return;
        }

        if (_grid.Columns[e.ColumnIndex] is SubhuGridCheckColumn)
        {
            _grid.ToggleCheck(e.RowIndex, e.ColumnIndex);
        }
        else if (_wasCurrent)
        {
            StartEdit();
        }
    }

    protected override void OnCellMouseDoubleClick(DataGridViewCellMouseEventArgs e)
    {
        base.OnCellMouseDoubleClick(e);
        if (e.RowIndex >= 0 && e.Button == MouseButtons.Left && !StartEdit() && !_grid.AllowEditing)
        {
            _grid.ActivateRow();
        }
    }

    protected override void OnColumnHeaderMouseClick(DataGridViewCellMouseEventArgs e)
    {
        base.OnColumnHeaderMouseClick(e);
        var column = _grid.Columns[e.ColumnIndex];
        if (e.Button == MouseButtons.Right)
        {
            ShowColumnMenu();
        }
        else if (e.Button == MouseButtons.Left && column.CanSort)
        {
            _grid.ToggleSort(column, append: ModifierKeys.HasFlag(Keys.Control));
        }
    }

    protected override void OnColumnDividerDoubleClick(DataGridViewColumnDividerDoubleClickEventArgs e)
    {
        // The native grid would measure all rows, which takes long for many of them.
        e.Handled = true;
        base.OnColumnDividerDoubleClick(e);
        var column = _grid.Columns[e.ColumnIndex];
        var width = TextRenderer.MeasureText(column.Title, Font).Width + LogicalToDeviceUnits(24);
        var first = Math.Max(0, FirstDisplayedScrollingRowIndex);
        for (var row = first; row < Math.Min(RowCount, first + DisplayedRowCount(includePartialRow: true)); row++)
        {
            width = Math.Max(width, TextRenderer.MeasureText(_grid.GetCellText(row, e.ColumnIndex), Font).Width + LogicalToDeviceUnits(14));
        }

        column.Width = Math.Clamp(ToLogical(width), 20, 800);
    }

    protected override void OnColumnWidthChanged(DataGridViewColumnEventArgs e)
    {
        base.OnColumnWidthChanged(e);
        _grid.OnNativeWidthChanged(e.Column.Index, ToLogical(e.Column.Width));
        OnColumnsMoved();
    }

    protected override void OnColumnDisplayIndexChanged(DataGridViewColumnEventArgs e)
    {
        base.OnColumnDisplayIndexChanged(e);
        OnColumnsMoved();
    }

    protected override void OnScroll(ScrollEventArgs e)
    {
        base.OnScroll(e);
        if (e.ScrollOrientation == ScrollOrientation.HorizontalScroll)
        {
            OnColumnsMoved();
        }
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        if (_grid is not null)
        {
            OnColumnsMoved();
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        LayoutFilters();
    }

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        if (_grid is not null)
        {
            ApplyTheme();
        }
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        InvalidateCurrent();
    }

    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        InvalidateCurrent();
    }

    protected override void OnCellToolTipTextNeeded(DataGridViewCellToolTipTextNeededEventArgs e)
    {
        if (e.RowIndex >= 0 && e.ColumnIndex >= 0)
        {
            var text = _grid.GetCellText(e.RowIndex, e.ColumnIndex);
            var isCut = TextRenderer.MeasureText(text, Font).Width + LogicalToDeviceUnits(8) > Columns[e.ColumnIndex].Width;
            e.ToolTipText = _grid.ItemAt(e.RowIndex) is { } item && _grid.ErrorAt(item, _grid.Columns[e.ColumnIndex]) is { } error
                ? error.Message : isCut ? text : string.Empty;
        }

        base.OnCellToolTipTextNeeded(e);
    }

    protected override void OnCellPainting(DataGridViewCellPaintingEventArgs e)
    {
        if (e.ColumnIndex < 0 || e.Graphics is not { } graphics)
        {
            return;
        }

        if (e.RowIndex < 0)
        {
            PaintTitle(graphics, e.CellBounds, _grid.Columns[e.ColumnIndex]);
        }
        else
        {
            PaintCell(graphics, e.CellBounds, e.RowIndex, e.ColumnIndex, e.State.HasFlag(DataGridViewElementStates.Selected));
        }

        e.Handled = true;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);

        // Not every change of the column positions has an event, for example when the scroll bar appears.
        Rectangle[] columns = [.. Columns.Cast<DataGridViewColumn>().Select(column => GetColumnDisplayRectangle(column.Index, cutOverflow: true))];
        if (!columns.AsSpan().SequenceEqual(_paintedColumns))
        {
            _paintedColumns = columns;
            BeginInvoke(OnColumnsMoved);
        }

        if (_grid.RowCount == 0 && _grid.HasFilter)
        {
            var area = new Rectangle(0, ColumnHeadersHeight, ClientSize.Width, RowTemplate.Height * (_grid.HasNewLine ? 4 : 2));
            ItemPainter.PaintText(this, e.Graphics, area, SubhuText.Get(SubhuTextKey.NoMatches), ThemeColors.TextMuted, HorizontalAlignment.Center);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _filterTimer.Dispose();
        }

        base.Dispose(disposing);
    }

    private SubhuGridColumn? CurrentColumn => CurrentCellAddress.X >= 0 ? _grid.Columns[CurrentCellAddress.X] : null;

    private bool StartEdit()
    {
        if (CurrentCellAddress.X < 0 || !_grid.CanEdit(CurrentCellAddress.X) || !BeginEdit(selectAll: true))
        {
            return false;
        }

        // The native grid gives the focus to the host only.
        (EditingControl as GridEditorHost)?.Editor?.Focus();
        return true;
    }

    private void OpenEditor(Keys keyData)
    {
        switch ((EditingControl as GridEditorHost)?.Editor)
        {
            case SubhuLookupBox lookup when keyData == Keys.F1:
                lookup.OpenLookup();
                break;
            case SubhuComboBox combo when keyData != Keys.F1:
                combo.DroppedDown = true;
                break;
            case SubhuDatePicker picker when keyData != Keys.F1:
                picker.OpenCalendar();
                break;
        }
    }

    private void LeaveGrid(bool forward)
    {
        var root = _grid.FindForm() ?? _grid.TopLevelControl;
        root?.SelectNextControl(_grid, forward, tabStopOnly: true, nested: true, wrap: true);
    }

    private int ToLogical(int width) => (int)Math.Round(width * 96f / DeviceDpi);

    private void InvalidateCurrent()
    {
        if (CurrentCellAddress.Y >= 0 && CurrentCellAddress.Y < RowCount)
        {
            InvalidateRow(CurrentCellAddress.Y);
        }
    }

    private void OnColumnsMoved()
    {
        LayoutFilters();
        _grid.OnColumnsMoved();
    }

    private Control GetFilter(SubhuGridColumn column)
    {
        if (_filters.TryGetValue(column, out var filter))
        {
            return filter;
        }

        // Not a tab stop, so that Tab goes to the rows first. Ctrl+F goes to the filters.
        if (column is SubhuGridCheckColumn)
        {
            var check = new SubhuCheckBox { ThreeState = true, CheckState = CheckState.Indeterminate, TabStop = false };
            check.CheckStateChanged += (_, _) =>
            {
                if (!_isUpdatingFilters)
                {
                    column.FilterText = check.CheckState switch
                    {
                        CheckState.Checked => bool.TrueString,
                        CheckState.Unchecked => bool.FalseString,
                        _ => string.Empty,
                    };
                }
            };
            filter = check;
        }
        else
        {
            var box = new SubhuTextBox { TabStop = false };
            box.TextChanged += (_, _) =>
            {
                if (!_isUpdatingFilters)
                {
                    _filterTimer.Stop();
                    _filterTimer.Start();
                }
            };
            filter = box;
        }

        _filters.Add(column, filter);
        Controls.Add(filter);
        return filter;
    }

    private void ApplyFilters()
    {
        _filterTimer.Stop();

        // Read all texts first: a changed filter shows the filters of all columns again.
        foreach (var (column, text) in _filters.Where(pair => pair.Value is SubhuTextBox).Select(pair => (pair.Key, pair.Value.Text)).ToArray())
        {
            column.FilterText = text;
        }
    }

    private bool FocusFilter()
    {
        FinishEdit();
        return CurrentColumn is { } column && _filters.TryGetValue(column, out var filter) && filter.Visible
            ? FocusOn(filter) : FocusNextFilter(from: -1, step: 1);
    }

    private bool FocusNextFilter(int from, int step)
    {
        var next = _filters.Where(pair => pair.Value.Visible)
            .Select(pair => (Place: pair.Key.Native!.DisplayIndex, Filter: pair.Value))
            .Where(pair => step > 0 ? pair.Place > from : pair.Place < from)
            .OrderBy(pair => pair.Place * step).FirstOrDefault().Filter;
        return next is not null && FocusOn(next);
    }

    // Focus() itself reports whether the outer control has the focus, but it passes it on to the text box in it.
    private static bool FocusOn(Control filter)
    {
        filter.Focus();
        return filter.ContainsFocus;
    }

    private bool ProcessFilterKey(Keys keyData)
    {
        var (column, filter) = _filters.First(pair => pair.Value.ContainsFocus);
        switch (keyData)
        {
            case Keys.Enter or Keys.Down:
                ApplyFilters();
                Focus();
                return true;
            case Keys.Escape:
                if (column.FilterText.Length > 0 || filter.Text.Length > 0)
                {
                    _filterTimer.Stop();
                    column.FilterText = string.Empty;
                    LayoutFilters();
                }
                else
                {
                    Focus();
                }

                return true;
            case Keys.Tab or (Keys.Shift | Keys.Tab):
                ApplyFilters();
                if (!FocusNextFilter(column.Native!.DisplayIndex, keyData == Keys.Tab ? 1 : -1))
                {
                    Focus();
                }

                return true;
            default:
                return false;
        }
    }

    private void ShowColumnMenu()
    {
        var menu = new SubhuContextMenuStrip { RightToLeft = RightToLeft };
        foreach (var column in _grid.Columns)
        {
            var isLast = column.IsVisible && _grid.Columns.Count(other => other.IsVisible) == 1;
            menu.Items.Add(new ToolStripMenuItem(column.Title.Replace("&", "&&", StringComparison.Ordinal), image: null, (_, _) => column.IsVisible = !column.IsVisible)
            {
                Checked = column.IsVisible,
                Enabled = !isLast,
            });
        }

        // The click of an item comes after the menu has closed.
        menu.Closed += (_, _) => BeginInvoke(menu.Dispose);
        menu.Show(MousePosition);
    }

    private void PaintTitle(Graphics graphics, Rectangle bounds, SubhuGridColumn column)
    {
        var title = bounds with { Height = _titleHeight };
        using (var brush = new SolidBrush(ThemeColors.Accent))
        {
            graphics.FillRectangle(brush, title);
        }

        if (bounds.Height > title.Height)
        {
            using var brush = new SolidBrush(ThemeColors.Background);
            graphics.FillRectangle(brush, bounds.X, title.Bottom, bounds.Width, bounds.Height - title.Height);
            PaintLines(graphics, bounds with { Y = title.Bottom, Height = bounds.Height - title.Height });
        }

        var text = title;
        if (_grid.SortOf(column) is { } sort)
        {
            var width = LogicalToDeviceUnits(sort.Position > 0 ? 28 : 18);
            var rightToLeft = RightToLeft == RightToLeft.Yes;
            var area = new Rectangle(rightToLeft ? title.X : title.Right - width, title.Y, width, title.Height);
            Painter.Chevron(graphics, area with { Width = LogicalToDeviceUnits(16) }, ThemeColors.OnAccent, up: !sort.IsDescending, this.Scale());
            if (sort.Position > 0)
            {
                TextRenderer.DrawText(
                    graphics, sort.Position.ToString(System.Globalization.CultureInfo.CurrentCulture), Font,
                    Rectangle.FromLTRB(area.X + LogicalToDeviceUnits(12), area.Y, area.Right, area.Bottom), ThemeColors.OnAccent,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }

            text = new Rectangle(rightToLeft ? title.X + width : title.X, title.Y, title.Width - width, title.Height);
        }

        ItemPainter.PaintText(this, graphics, text, column.Title, ThemeColors.OnAccent, column.Alignment);
    }

    private void PaintCell(Graphics graphics, Rectangle bounds, int row, int index, bool isSelected)
    {
        var column = _grid.Columns[index];
        var item = _grid.ItemAt(row);
        var isCurrent = CurrentCellAddress == new Point(index, row);

        // In a list the whole row is selected. In an entry grid the current cell has an outline instead.
        isSelected &= !_grid.AllowEditing || MultiSelect;
        var fill = !Enabled ? ThemeColors.DisabledSurface
            : isSelected ? ThemeColors.AccentSubtle
            : _grid.AllowEditing && !column.CanWrite && item is not null ? ThemeColors.DisabledSurface : ThemeColors.Surface;
        using (var brush = new SolidBrush(fill))
        {
            graphics.FillRectangle(brush, bounds);
        }

        PaintLines(graphics, bounds);
        var rightToLeft = RightToLeft == RightToLeft.Yes;
        if (isSelected && Columns[index].DisplayIndex == FirstDisplayIndex())
        {
            using var accent = new SolidBrush(ThemeColors.Accent);
            var width = LogicalToDeviceUnits(3);
            graphics.FillRectangle(accent, rightToLeft ? bounds.Right - width : bounds.X, bounds.Y, width, bounds.Height - 1);
        }

        var color = !Enabled ? ThemeColors.DisabledText
            : isSelected ? ThemeColors.SelectedText : item is null ? ThemeColors.TextMuted : ThemeColors.Text;
        var text = bounds;
        var error = item is null ? null : _grid.ErrorAt(item, column);
        if (error is not null)
        {
            var size = LogicalToDeviceUnits(14);
            var gap = LogicalToDeviceUnits(4);
            var glyph = new Rectangle(rightToLeft ? bounds.X + gap : bounds.Right - size - gap, bounds.Y + (bounds.Height - size) / 2, size, size);
            Painter.SeverityGlyph(graphics, glyph, SubhuSeverity.Error, ThemeColors.Error, ThemeColors.OnAccent, this.Scale());
            text = new Rectangle(rightToLeft ? bounds.X + size + gap : bounds.X, bounds.Y, bounds.Width - size - gap, bounds.Height);
        }

        if (column is SubhuGridCheckColumn check)
        {
            if (item is not null)
            {
                PaintCheck(graphics, bounds, check.IsChecked(item), column.Alignment);
            }
        }
        else
        {
            ItemPainter.PaintText(this, graphics, text, _grid.GetCellText(row, index), color, item is null ? HorizontalAlignment.Left : column.Alignment);
        }

        if (error is not null || (isCurrent && ContainsFocus))
        {
            Painter.Box(
                graphics, new Rectangle(bounds.X, bounds.Y, bounds.Width - 1, bounds.Height - 1), 0, Color.Transparent,
                error is not null ? ThemeColors.Error : ThemeColors.Accent, LogicalToDeviceUnits(isCurrent && ContainsFocus ? 2 : 1));
        }
    }

    private void PaintCheck(Graphics graphics, Rectangle bounds, bool isChecked, HorizontalAlignment alignment)
    {
        var size = LogicalToDeviceUnits(16);
        var x = alignment == HorizontalAlignment.Center ? bounds.X + (bounds.Width - size) / 2
            : alignment == HorizontalAlignment.Right != (RightToLeft == RightToLeft.Yes) ? bounds.Right - size - LogicalToDeviceUnits(6)
            : bounds.X + LogicalToDeviceUnits(6);
        var box = new Rectangle(x, bounds.Y + (bounds.Height - size) / 2, size, size);
        Painter.Box(
            graphics, box, LogicalToDeviceUnits(3), isChecked ? ThemeColors.Accent : ThemeColors.Surface,
            isChecked ? ThemeColors.Accent : ThemeColors.BorderStrong, LogicalToDeviceUnits(1));
        if (isChecked)
        {
            Painter.Check(graphics, box, ThemeColors.OnAccent, this.Scale());
        }
    }

    private int FirstDisplayIndex() => Columns.GetFirstColumn(DataGridViewElementStates.Visible)?.DisplayIndex ?? 0;

    private void PaintLines(Graphics graphics, Rectangle bounds)
    {
        using var pen = new Pen(ThemeColors.Border);
        var x = RightToLeft == RightToLeft.Yes ? bounds.X : bounds.Right - 1;
        graphics.DrawLine(pen, x, bounds.Y, x, bounds.Bottom - 1);
        graphics.DrawLine(pen, bounds.X, bounds.Bottom - 1, bounds.Right - 1, bounds.Bottom - 1);
    }
}
