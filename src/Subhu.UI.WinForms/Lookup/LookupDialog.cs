using Subhu.UI.WinForms.Infrastructure;

namespace Subhu.UI.WinForms;

/// <summary>The search window of a <see cref="SubhuLookupBox"/>. The arrow keys move in the list while the user types.</summary>
internal sealed class LookupDialog : SubhuForm
{
    private const int SearchDelay = 200;

    private readonly SubhuLookupSource _source;
    private readonly Action<Exception> _onFailed;
    private readonly SubhuTextBox _search;
    private readonly LookupList _list;
    private readonly SubhuLabel _status;
    private readonly SubhuButton _cancel;
    private readonly System.Windows.Forms.Timer _delay = new() { Interval = SearchDelay };
    private CancellationTokenSource? _running;
    private bool _acceptWhenReady;

    public LookupDialog(SubhuLookupBox editor, SubhuLookupSource source, string query, Action<Exception> onFailed)
    {
        _source = source;
        _onFailed = onFailed;

        SuspendLayout();
        Font = editor.Font;
        RightToLeft = editor.RightToLeft;
        Text = source.Title.Length > 0 ? source.Title : SubhuText.Get(SubhuTextKey.Search);
        FormBorderStyle = FormBorderStyle.SizableToolWindow;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        KeyPreview = false;
        SubhuUI.SetKeyboardNavigation(this, enabled: false);

        var gap = editor.LogicalToDeviceUnits(SubhuTheme.Metrics.Spacing);
        _search = new SubhuTextBox
        {
            Text = query,
            PlaceholderText = SubhuText.Get(SubhuTextKey.Search),
            AccessibleName = SubhuText.Get(SubhuTextKey.Search),
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 0, gap),
            TabIndex = 0,
        };
        _list = new LookupList(source.Columns) { AccessibleName = Text, Dock = DockStyle.Fill, Margin = Padding.Empty, TabIndex = 1 };
        var header = new LookupHeader(_list) { Dock = DockStyle.Fill, Margin = Padding.Empty };
        header.Visible = source.Columns.Any(column => column.Title.Length > 0);
        _status = new SubhuLabel { IsMuted = true, UseMnemonic = false, Anchor = AnchorStyles.Left, Margin = Padding.Empty };
        var accept = new SubhuButton { Text = SubhuText.Get(SubhuTextKey.Ok), Kind = SubhuButtonKind.Primary, AutoSize = true, TabIndex = 0 };
        accept.Click += (_, _) => Accept();
        _cancel = new SubhuButton
        {
            Text = SubhuText.Get(SubhuTextKey.Cancel), DialogResult = DialogResult.Cancel, AutoSize = true, TabIndex = 1,
            Margin = new Padding(gap, 0, 0, 0),
        };
        accept.Margin = Padding.Empty;
        CancelButton = _cancel;

        var bar = new TableLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, ColumnCount = 3, Margin = new Padding(0, gap, 0, 0), TabIndex = 2 };
        bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        bar.ColumnStyles.Add(new ColumnStyle());
        bar.ColumnStyles.Add(new ColumnStyle());
        bar.Controls.Add(_status, 0, 0);
        bar.Controls.Add(accept, 1, 0);
        bar.Controls.Add(_cancel, 2, 0);

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(gap) };
        layout.RowStyles.Add(new RowStyle());
        layout.RowStyles.Add(new RowStyle());
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle());
        layout.Controls.Add(_search, 0, 0);
        layout.Controls.Add(header, 0, 1);
        layout.Controls.Add(_list, 0, 2);
        layout.Controls.Add(bar, 0, 3);
        Controls.Add(layout);

        PlaceNextTo(editor, 2 * gap);
        ResumeLayout(performLayout: true);

        _search.TextChanged += (_, _) =>
        {
            _acceptWhenReady = false;
            _delay.Stop();
            _delay.Start();
        };
        _delay.Tick += (_, _) => StartSearch();
        _list.DoubleClick += (_, _) => Accept();
    }

    public LookupRow? SelectedRow { get; private set; }

    private bool IsSearching => _delay.Enabled || _running is not null;

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        _search.Focus();
        _search.SelectAll();
        StartSearch();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        switch (keyData)
        {
            case Keys.Enter when !_cancel.Focused:
                Accept();
                return true;
            case Keys.F5:
                StartSearch();
                return true;
            case Keys.Up or Keys.Down or Keys.PageUp or Keys.PageDown when _search.ContainsFocus:
                MoveSelection(keyData);
                return true;
            default:
                return base.ProcessCmdKey(ref msg, keyData);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _delay.Dispose();
            _running?.Cancel();
            _running = null;
        }

        base.Dispose(disposing);
    }

    private void StartSearch()
    {
        _delay.Stop();
        _ = SearchAsync();
    }

    private async Task SearchAsync()
    {
        _running?.Cancel();
        using var current = new CancellationTokenSource();
        _running = current;
        _status.Text = SubhuText.Get(SubhuTextKey.Busy);
        try
        {
            var rows = await _source.SearchAsync(_search.Text.Trim(), SubhuLookupBox.MaximumRows, current.Token);
            if (_running == current)
            {
                _running = null;
                ShowRows(rows);
            }
        }
        catch (Exception exception)
        {
            // An error of a search that a newer one replaced is of no interest.
            if (_running == current)
            {
                _running = null;
                _acceptWhenReady = false;
                _list.Items.Clear();
                ShowStatus(SubhuText.Get(SubhuTextKey.SearchFailed));
                _onFailed(exception);
            }
        }
    }

    private void ShowRows(IReadOnlyList<LookupRow> rows)
    {
        _list.BeginUpdate();
        _list.Items.Clear();
        _list.Items.AddRange([.. rows]);
        _list.EndUpdate();
        if (rows.Count > 0)
        {
            _list.SelectedIndex = 0;
        }

        ShowStatus(
            rows.Count == 0 ? SubhuText.Get(SubhuTextKey.NoMatches)
            : rows.Count >= SubhuLookupBox.MaximumRows ? SubhuText.Get(SubhuTextKey.MoreMatches) : string.Empty);

        if (_acceptWhenReady)
        {
            _acceptWhenReady = false;
            if (rows.Count == 1)
            {
                Accept();
            }
        }
    }

    private void ShowStatus(string text)
    {
        _status.Text = text;
        _search.Announce(text);
    }

    private void Accept()
    {
        if (IsSearching)
        {
            // The rows on the screen belong to an older text.
            _acceptWhenReady = true;
            if (_delay.Enabled)
            {
                StartSearch();
            }

            return;
        }

        if (_list.SelectedItem is LookupRow row)
        {
            SelectedRow = row;
            DialogResult = DialogResult.OK;
        }
    }

    private void MoveSelection(Keys key)
    {
        if (_list.Items.Count == 0)
        {
            return;
        }

        var page = Math.Max(1, _list.ClientSize.Height / _list.ItemHeight - 1);
        var offset = key switch
        {
            Keys.Up => -1,
            Keys.Down => 1,
            Keys.PageUp => -page,
            _ => page,
        };
        _list.SelectedIndex = Math.Clamp(_list.SelectedIndex + offset, 0, _list.Items.Count - 1);
        _search.Announce(_list.SelectedItem!.ToString()!);
    }

    private void PlaceNextTo(SubhuLookupBox editor, int padding)
    {
        var width = _list.ColumnsWidth(editor) + SystemInformation.VerticalScrollBarWidth + padding + editor.LogicalToDeviceUnits(4);
        ClientSize = new Size(Math.Max(width, Math.Max(editor.Width, editor.LogicalToDeviceUnits(360))), editor.LogicalToDeviceUnits(380));

        var screen = Screen.FromControl(editor).WorkingArea;
        Size = new Size(Math.Min(Width, screen.Width), Math.Min(Height, screen.Height));
        MinimumSize = new Size(Math.Min(Width, editor.LogicalToDeviceUnits(300)), Math.Min(Height, editor.LogicalToDeviceUnits(240)));

        // Below the editor, or above it when there is no room, and always on the screen.
        var field = editor.RectangleToScreen(editor.ClientRectangle);
        var x = editor.RightToLeft == RightToLeft.Yes ? field.Right - Width : field.Left;
        var y = field.Bottom + Height <= screen.Bottom ? field.Bottom : field.Top - Height;
        Location = new Point(
            Math.Clamp(x, screen.Left, screen.Right - Width), Math.Clamp(y, screen.Top, screen.Bottom - Height));
    }
}

/// <summary>A list that shows the cells of each row in columns.</summary>
internal sealed class LookupList(IReadOnlyList<LookupColumn> columns) : SubhuListBox
{
    public int ColumnsWidth(Control scale) => columns.Sum(column => scale.LogicalToDeviceUnits(column.Width));

    /// <summary>Calls back with the number, definition and area of each column. The last one takes the space that is left.</summary>
    public void ForEachColumn(Rectangle row, Action<int, LookupColumn, Rectangle> paint)
    {
        var used = 0;
        for (var index = 0; index < columns.Count; index++)
        {
            var width = index == columns.Count - 1 ? Math.Max(0, row.Width - used) : LogicalToDeviceUnits(columns[index].Width);
            var x = RightToLeft == RightToLeft.Yes ? row.Right - used - width : row.X + used;
            paint(index, columns[index], new Rectangle(x, row.Y, width, row.Height));
            used += width;
        }
    }

    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        if (e.Index < 0 || Items[e.Index] is not LookupRow row)
        {
            return;
        }

        ItemPainter.Paint(this, e, text: null);
        var isSelected = (e.State & DrawItemState.Selected) != 0;
        ForEachColumn(e.Bounds, (index, column, area) =>
            ItemPainter.PaintText(this, e.Graphics, area, row.Cells[index], isSelected, column.Alignment));
    }
}

/// <summary>The column titles above a <see cref="LookupList"/>.</summary>
internal sealed class LookupHeader : Control
{
    private readonly LookupList _list;

    public LookupHeader(LookupList list)
    {
        _list = list;
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw,
            true);
        SetStyle(ControlStyles.Selectable, false);
        Height = list.ItemHeight;
        list.FontChanged += (_, _) => Height = list.ItemHeight;
        list.SizeChanged += (_, _) => Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(ThemeColors.Accent);

        // Leave out the scroll bar of the list, so that titles and values are aligned.
        var width = _list.ClientSize.Width;
        var x = RightToLeft == RightToLeft.Yes ? Width - width - 1 : 1;
        _list.ForEachColumn(new Rectangle(x, 0, width, Height), (_, column, area) =>
            ItemPainter.PaintText(_list, e.Graphics, area, column.Title, ThemeColors.OnAccent, column.Alignment));
    }
}
