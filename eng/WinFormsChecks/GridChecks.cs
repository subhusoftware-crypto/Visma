using System.ComponentModel;
using System.Data;
using System.Diagnostics;

namespace Subhu.UI.WinForms.Checks;

/// <summary>The checks of the data grid. They have their own process, so that they run at the same time as the others.</summary>
internal static partial class Program
{
    private static void RunGridChecks()
    {
        Run("Grid shows and sorts rows", GridSorting);
        Run("Grid filters rows", GridFilters);
        Run("Grid places its filters under the titles", GridLayout);
        Run("Grid calculates totals", GridTotals);
        Run("Grid entry goes from cell to cell", GridEntry);
        Run("Grid keeps wrong values with an error", GridErrors);
        Run("Grid lookup, choice, date and check cells", GridEditors);
        Run("Grid removes and cancels lines", GridDeleting);
        Run("Grid works with a table", GridTable);
        Run("Grid follows changes in the list", GridChanges);
        Run("Grid as a list opens rows", GridList);
        Run("Grid columns can be changed", GridColumns);
        Run("Grid is quick with 100,000 rows", GridSpeed);
    }

    private static void GridSorting()
    {
        List<Line> lines = [new("b", 10, 2), new("A", 9, 1), new("c", 10, 1), new("a", null, 3)];
        var (grid, name, quantity) = CreateGrid(lines);
        using var form = Show(grid);
        AreEqual("b,A,c,a", Names(grid), "the order of the list");
        AreEqual("10.00", ViewOf(grid)[1, 0].FormattedValue, "formatted cell");
        grid.SelectItem(lines[2]);
        grid.SortBy(quantity);
        AreEqual("a,A,b,c", Names(grid), "numbers sort as numbers, empty first");
        IsTrue(ReferenceEquals(grid.CurrentItem, lines[2]), "the current row stays the same");
        grid.SortBy(quantity, descending: true);
        AreEqual("b,c,A,a", Names(grid), "descending, equal rows keep their order");
        grid.SortBy(name, append: true, descending: true);
        AreEqual("c,b,A,a", Names(grid), "second column");
        grid.SortBy(name);
        AreEqual("A,a,b,c", Names(grid), "text without case");

        var view = ViewOf(grid);
        var title = view.GetCellDisplayRectangle(1, -1, cutOverflow: true);
        WindowDriver.Click(view, new Point(title.X + 30, title.Y + 8));
        AreEqual("a,A,b,c", Names(grid), "a click sorts");
        WindowDriver.Click(view, new Point(title.X + 30, title.Y + 8));
        AreEqual("b,c,A,a", Names(grid), "a second click reverses");
        grid.SortBy(null);
        AreEqual("b,A,c,a", Names(grid) + (lines[0].Name == "b" ? "" : "!"), "the list itself was not sorted");
        IsTrue(view[0, 0].AccessibilityObject.Value == "b", "screen readers get the text of a cell");
    }

    private static void GridFilters()
    {
        List<Line> lines = [new("Rice", 10, 2) { Date = new(2026, 1, 5) }, new("Brown rice", 5.5m, 1) { IsActive = true }, new("Oil", null, 3)];
        var (grid, name, quantity) = CreateGrid(lines);
        var date = new SubhuGridDateColumn("Date", nameof(Line.Date));
        var active = new SubhuGridCheckColumn("Active", nameof(Line.IsActive));
        grid.Columns.Add(date);
        grid.Columns.Add(active);
        grid.ShowFilterRow = true;
        using var form = Show(grid);
        AreEqual("Rice,Brown rice", Filter(name, "RICE"), "text");
        AreEqual("Rice", Filter(quantity, ">5.5"), "greater");
        AreEqual("Rice,Brown rice", Filter(quantity, ">= 5.5"), "greater or equal");
        AreEqual("Brown rice", Filter(quantity, "5..6"), "range");
        AreEqual("Brown rice", Filter(quantity, "..6"), "open range");
        AreEqual("Rice", Filter(quantity, "10"), "equal");
        AreEqual("Brown rice,Oil", Filter(quantity, "<>10"), "not equal");
        AreEqual("Rice,Brown rice,Oil", Filter(quantity, ">x"), "a filter that cannot be read has no effect");
        AreEqual("Rice", Filter(date, "01/01/2026..01/31/2026"), "dates");
        AreEqual("Brown rice", Filter(active, "true"), "check box");
        AreEqual("", Filter(name, "nothing"), "no rows");
        IsTrue(grid.CurrentItem is null && !grid.SelectItem(lines[0]), "no current row");
        grid.ClearFilters();
        AreEqual(3, grid.RowCount, "cleared");

        ViewOf(grid).Focus();
        WindowDriver.Press(Keys.Control | Keys.F);
        TypeKeys(Keys.O, Keys.I);
        WindowDriver.Press(Keys.Enter);
        AreEqual("Oil", Names(grid), "typed in the filter row");
        IsTrue(ViewOf(grid).Focused, "Enter goes to the rows");
        WindowDriver.Press(Keys.Control | Keys.F);
        WindowDriver.Press(Keys.Escape);
        AreEqual(3, grid.RowCount, "Escape clears the filter");
        WindowDriver.Press(Keys.Tab);
        TypeKeys(Keys.D1, Keys.D0);
        Thread.Sleep(300);
        Application.DoEvents();
        AreEqual("Rice", Names(grid), "Tab goes to the next filter, and it works without Enter");

        string Filter(SubhuGridColumn column, string text)
        {
            grid.ClearFilters();
            column.FilterText = text;
            return Names(grid);
        }
    }

    private static void GridLayout()
    {
        var lines = Enumerable.Range(0, 100).Select(index => new Line("n" + index, index, 1)).ToList();
        var (grid, name, quantity) = CreateGrid(lines);
        name.FillsSpace = true;
        grid.ShowFilterRow = true;
        grid.SortBy(quantity, descending: true);
        using var tabs = new TabControl { Size = new Size(380, 400) };
        tabs.TabPages.Add("First");
        tabs.TabPages.Add(new TabPage("Second") { Controls = { grid } });
        grid.Dock = DockStyle.Fill;
        using var form = Show(tabs);
        tabs.SelectedIndex = 1;
        Settle();
        IsTrue(ReferenceEquals(grid.CurrentItem, lines[^1]), "a list that is sorted before it is shown starts at its first row");
        Compare("on a page that is shown later");
        form.RightToLeft = RightToLeft.Yes;
        Settle();
        Compare("right to left");
        form.Width += 60;
        tabs.Width += 60;
        Settle();
        Compare("after a new size");

        void Settle()
        {
            Application.DoEvents();
            ViewOf(grid).Refresh();
            Application.DoEvents();
        }

        void Compare(string when)
        {
            var view = ViewOf(grid);
            var boxes = view.Controls.OfType<SubhuTextBox>().Where(box => box.Visible).ToArray();
            AreEqual(2, boxes.Length, "filters " + when);
            foreach (var column in new SubhuGridColumn[] { name, quantity })
            {
                var box = boxes.Single(box => box.AccessibleName!.EndsWith(column.Title, StringComparison.Ordinal));
                var area = view.GetColumnDisplayRectangle(grid.Columns.IndexOf(column), cutOverflow: true);
                IsTrue(area.Left <= box.Left && box.Right <= area.Right && box.Width > area.Width - 10, $"{column.Title} {when}: {box.Bounds} in {area}");
            }
        }
    }

    private static void GridTotals()
    {
        var (grid, name, quantity) = CreateGrid([new("a", 1, 2), new("b", 4, 1), new("c", null, 3)]);
        using var form = Show(grid);
        var height = ViewOf(grid).Height;
        name.Total = SubhuGridTotal.Count;
        IsTrue(ViewOf(grid).Height < height, "the line appears");
        AreEqual(3m, grid.GetTotal(name), "count");
        foreach (var (total, expected) in new[]
        {
            (SubhuGridTotal.Sum, 5m), (SubhuGridTotal.Average, 2.5m), (SubhuGridTotal.Minimum, 1m), (SubhuGridTotal.Maximum, 4m),
        })
        {
            quantity.Total = total;
            AreEqual(expected, grid.GetTotal(quantity), total.ToString());
        }

        quantity.Total = SubhuGridTotal.Sum;
        name.FilterText = "b";
        AreEqual((1m, 4m), (grid.GetTotal(name), grid.GetTotal(quantity)), "only the rows that are shown");
    }

    private static void GridEntry()
    {
        List<Line> lines = [new("a", 1, 2)];
        var (grid, name, quantity) = CreateGrid(lines);
        var amount = new SubhuGridNumberColumn("Amount") { DecimalPlaces = 2, Total = SubhuGridTotal.Sum }.From((Line line) => (line.Quantity ?? 0) * line.Rate);
        var rate = new SubhuGridNumberColumn("Rate", nameof(Line.Rate)) { DecimalPlaces = 2 };
        grid.Columns.Add(amount);
        grid.Columns.Add(rate);
        (grid.AllowEditing, grid.AllowNewRows) = (true, true);
        var before = new SubhuTextBox();
        var after = new SubhuTextBox();
        using var form = Show(before, grid, after);
        grid.Location = new Point(10, 40);
        after.Location = new Point(10, 400);
        var view = ViewOf(grid);
        AreEqual((1, 2), (grid.RowCount, view.RowCount), "an empty line at the end is not a row");

        before.Focus();
        WindowDriver.Press(Keys.Tab);
        IsTrue(view.Focused, "Tab goes into the grid");
        TypeKeys(Keys.X, Keys.Y);
        WindowDriver.Press(Keys.Enter);
        AreEqual(("xy", 1), (lines[0].Name, view.CurrentCellAddress.X), "typing replaces, Enter goes on");
        TypeKeys(Keys.D3, Keys.OemPeriod, Keys.D5);
        WindowDriver.Press(Keys.Enter);
        AreEqual((3.5m, 3), (lines[0].Quantity, view.CurrentCellAddress.X), "Enter skips the calculated column");
        AreEqual(("7.00", 7m), ((string)view[2, 0].Value!, grid.GetTotal(amount)), "calculated again");
        WindowDriver.Press(Keys.Enter | Keys.Shift);
        AreEqual(1, view.CurrentCellAddress.X, "Shift+Enter goes back");
        WindowDriver.Press(Keys.F2);
        TypeKeys(Keys.D9);
        WindowDriver.Press(Keys.Escape);
        AreEqual((3.5m, false), (lines[0].Quantity, view.IsCurrentCellInEditMode), "Escape undoes the cell");
        WindowDriver.Press(Keys.Enter);
        WindowDriver.Press(Keys.Enter);
        AreEqual((new Point(0, 1), 1), (view.CurrentCellAddress, lines.Count), "the empty line");

        TypeKeys(Keys.B);
        AreEqual("b", view.EditingControl!.Controls[0].Text, "the first character is kept");
        WindowDriver.Press(Keys.Enter);
        AreEqual((2, "b", 3), (lines.Count, lines[1].Name, view.RowCount), "a new row, and the next empty line");
        TypeKeys(Keys.D2);
        WindowDriver.Press(Keys.Down);
        AreEqual((2m, new Point(1, 2)), (lines[1].Quantity, view.CurrentCellAddress), "Down accepts and goes to the next line");
        WindowDriver.Press(Keys.Enter);
        IsTrue(after.ContainsFocus && lines.Count == 2, "Enter on the empty line leaves the grid");

        // The row must not jump away or disappear while the user works in it.
        grid.SortBy(name);
        name.FilterText = "b";
        grid.Focus();
        view.CurrentCell = view[0, 0];
        TypeKeys(Keys.Z);
        WindowDriver.Press(Keys.Enter);
        AreEqual("z", Names(grid), "the row stays after a change");
        IsTrue(ReferenceEquals(grid.CurrentItem, lines[1]), "and stays the current one");

        // Leaving with an open editor.
        TypeKeys(Keys.D8);
        after.Focus();
        AreEqual(8m, lines[1].Quantity, "leaving the grid reads the editor");
        grid.AllowEditing = false;
        grid.Focus();
        TypeKeys(Keys.D9);
        AreEqual((8m, 0), (lines[1].Quantity, view.RowCount), "a list cannot be changed");
    }

    private static void GridErrors()
    {
        List<Line> lines = [new("a", 1, 2), new("", 5, 2)];
        var (grid, name, quantity) = CreateGrid(lines);
        name.IsRequired = true;
        quantity.Maximum = 100;
        var strict = new SubhuGridNumberColumn("Strict", nameof(Line.Strict));
        grid.Columns.Add(strict);
        grid.AllowEditing = true;
        var other = new SubhuTextBox { TabIndex = 1 };
        using var form = Show(grid, other);
        var view = ViewOf(grid);
        grid.Focus();
        view.CurrentCell = view[1, 0];
        TypeKeys(Keys.D5, Keys.X);
        WindowDriver.Press(Keys.Enter);
        AreEqual((1m, "5x"), (lines[0].Quantity, (string)view[1, 0].Value!), "the row keeps its value, the cell the typed text");
        IsTrue(grid.ActiveError.Contains("Quantity", StringComparison.Ordinal), "the error names the column");
        view.CurrentCell = view[1, 0];
        WindowDriver.Press(Keys.F2);
        AreEqual("5x", view.EditingControl!.Controls[0].Text, "the wrong text can be corrected");
        WindowDriver.Press(Keys.D7);
        WindowDriver.Press(Keys.Enter);
        AreEqual((7m, ""), (lines[0].Quantity, grid.ActiveError), "corrected");
        view.CurrentCell = view[1, 0];
        TypeKeys(Keys.D9, Keys.D9, Keys.D9);
        WindowDriver.Press(Keys.Enter);
        AreEqual((7m, "999"), (lines[0].Quantity, (string)view[1, 0].Value!), "out of range");
        WindowDriver.Press(Keys.D5);
        WindowDriver.Press(Keys.Enter);
        AreEqual("", ErrorOf(1), "the next cell is not affected");

        view.CurrentCell = view[1, 0];
        TypeKeys(Keys.D3);
        WindowDriver.Press(Keys.Enter);
        TypeKeys(Keys.D1, Keys.D3);
        WindowDriver.Press(Keys.Enter);
        AreEqual(("No 13", "13"), (ErrorOf(0), (string)view[2, 0].Value!), "a property that refuses the value");
        view.CurrentCell = view[2, 0];
        WindowDriver.Press(Keys.Delete);
        IsTrue(ErrorOf(0).Length > 0 && lines[0].Strict == 5, "a number that cannot be empty");
        TypeKeys(Keys.D6);
        WindowDriver.Press(Keys.Enter);
        AreEqual(6, lines[0].Strict, "corrected");

        name.FilterText = "a";
        IsTrue(!grid.ValidateInput(), "a required cell in a row that is not shown");
        AreEqual(new Point(0, 1), view.CurrentCellAddress, "goes to the cell");
        lines[1].Name = "b";
        IsTrue(grid.ValidateInput() && grid.ActiveError == "", "filled in");
        grid.ValidatingRow += (_, e) =>
        {
            if (((Line)e.Item).Quantity == 5)
            {
                e.SetError(quantity, "Not five.");
            }
        };
        IsTrue(!SubhuValidation.Validate(form) && grid.ActiveError.EndsWith("Not five.", StringComparison.Ordinal) && grid.ContainsFocus, "a rule of the application");
        view.CurrentCell = view[1, 1];
        TypeKeys(Keys.D4);
        other.Focus();
        AreEqual("", grid.ActiveError, "checked again when the row is left");

        grid.DataSource = new List<Line>();
        IsTrue(grid.ValidateInput(), "an empty grid");
        grid.IsRequired = true;
        IsTrue(!grid.ValidateInput() && grid.ActiveError.Length > 0, "that is required");

        string ErrorOf(int row) => grid.ActiveError.StartsWith($"Line {row + 1},", StringComparison.Ordinal) ? grid.ActiveError.Split(": ")[1] : "";
    }

    private static void GridEditors()
    {
        List<Line> lines = [new("a", 1, 2)];
        var grid = new SubhuDataGrid { Size = new Size(380, 200), AllowEditing = true, AllowNewRows = true };
        var customer = new SubhuGridLookupColumn("Customer", nameof(Line.CustomerId), nameof(Line.CustomerName)) { Source = Customers(), Width = 90, IsRequired = true };
        var unit = new SubhuGridChoiceColumn("Unit", nameof(Line.UnitId)) { Width = 80 }.SetItems([(1L, "Piece"), (2L, "Box")], choice => choice.Item2, choice => choice.Item1);
        var date = new SubhuGridDateColumn("Date", nameof(Line.Date)) { Width = 90 };
        var active = new SubhuGridCheckColumn("Active", nameof(Line.IsActive));
        grid.Columns.Add(customer);
        grid.Columns.Add(unit);
        grid.Columns.Add(date);
        grid.Columns.Add(active);
        grid.DataSource = lines;
        object? picked = null;
        grid.CellValueChanged += (_, e) => picked = e.PickedItem ?? picked;
        using var form = Show(grid);
        var view = ViewOf(grid);
        grid.Focus();

        TypeKeys(Keys.P, Keys.O, Keys.K);
        WindowDriver.Press(Keys.Enter);
        AreEqual((3, "Pokhara Traders", 1), (lines[0].CustomerId, lines[0].CustomerName, view.CurrentCellAddress.X), "Enter picks the only match and goes on");
        IsTrue(picked is Customer { Balance: 99 }, "the application gets the picked row");
        view.CurrentCell = view[0, 0];
        WhileOpen(
            () => WindowDriver.Press(Keys.F1),
            dialog =>
            {
                WindowDriver.Press(Keys.Down);
                WindowDriver.Press(Keys.Enter);
            });
        WindowDriver.Press(Keys.Enter);
        AreEqual((2, "Everest Stores", 1), (lines[0].CustomerId, lines[0].CustomerName, view.CurrentCellAddress.X), "F1 opens the window");
        view.CurrentCell = view[0, 0];
        TypeKeys(Keys.Q, Keys.Q);
        WindowDriver.Press(Keys.Tab);
        IsTrue(lines[0].CustomerId == 2 && grid.ActiveError.Length > 0, "a text that was not picked");
        view.CurrentCell = view[0, 0];
        WindowDriver.Press(Keys.Delete);
        AreEqual((0, ""), (lines[0].CustomerId, lines[0].CustomerName), "Delete clears key and text");
        IsTrue(!grid.ValidateInput(), "a key of zero is empty");
        lines[0].CustomerId = 1;

        view.CurrentCell = view[1, 0];
        WindowDriver.Press(Keys.B);
        WindowDriver.Press(Keys.Enter);
        AreEqual((2, "Box", 2), (lines[0].UnitId, (string)view[1, 0].Value!, view.CurrentCellAddress.X), "the first letter chooses");
        view.CurrentCell = view[1, 0];
        WindowDriver.Press(Keys.F4);
        IsTrue(((ComboBox)view.EditingControl!.Controls.Cast<Control>().Single(control => control.Visible)).DroppedDown, "F4 opens the list");
        WindowDriver.Press(Keys.Up);
        WindowDriver.Press(Keys.Enter);
        WindowDriver.Press(Keys.Enter);
        AreEqual((1, 2), (lines[0].UnitId, view.CurrentCellAddress.X), "Enter closes the list, then goes on");

        TypeKeys(Keys.D3, Keys.OemQuestion, Keys.D4, Keys.OemQuestion, Keys.D2, Keys.D0, Keys.D2, Keys.D6);
        WindowDriver.Press(Keys.Enter);
        AreEqual((new DateOnly(2026, 3, 4), 3), (lines[0].Date, view.CurrentCellAddress.X), "date");
        WindowDriver.Press(Keys.Space);
        IsTrue(lines[0].IsActive, "Space checks");
        var cell = view.GetCellDisplayRectangle(3, 0, cutOverflow: true);
        WindowDriver.Click(view, new Point(cell.X + cell.Width / 2, cell.Y + cell.Height / 2));
        IsTrue(!lines[0].IsActive, "a click changes it back");
        view.CurrentCell = view[3, 1];
        WindowDriver.Press(Keys.Space);
        AreEqual((2, true, 3), (lines.Count, lines[1].IsActive, view.RowCount), "Space on the empty line adds a row");
    }

    private static void GridDeleting()
    {
        List<Line> lines = [new("a", 1, 2), new("b", 2, 2), new("b", 2, 2)];
        var (grid, _, _) = CreateGrid(lines);
        (grid.AllowEditing, grid.AllowNewRows, grid.AllowDeletingRows) = (true, true, true);
        using var form = Show(grid);
        var view = ViewOf(grid);
        grid.Focus();
        var last = lines[2];
        grid.SelectItem(last);
        WhileOpen(() => WindowDriver.Press(Keys.Control | Keys.Delete), _ => WindowDriver.Press(Keys.Enter));
        AreEqual(3, lines.Count, "the safe answer keeps the line");
        var asks = false;
        var cancel = true;
        grid.RowDeleting += (_, e) => (e.AskUser, e.Cancel) = (asks, cancel);
        WindowDriver.Press(Keys.Control | Keys.Delete);
        AreEqual(3, lines.Count, "canceled by the application");
        cancel = false;
        WindowDriver.Press(Keys.Control | Keys.Delete);
        IsTrue(lines.Count == 2 && !lines.Contains(last, ReferenceEqualityComparer.Instance) && grid.RowCount == 2, "the right one of two equal rows");

        view.CurrentCell = view[0, 2];
        TypeKeys(Keys.N);
        WindowDriver.Press(Keys.Enter);
        AreEqual(3, lines.Count, "new line");
        WindowDriver.Press(Keys.Escape);
        AreEqual((2, 3), (lines.Count, view.RowCount), "Escape removes a new line");
    }

    private static void GridTable()
    {
        using var table = new DataTable();
        table.Columns.Add("Name", typeof(string)).AllowDBNull = false;
        table.Columns.Add("Quantity", typeof(int));
        table.Columns.Add("Double", typeof(int), "Quantity * 2");
        table.Rows.Add("a", 1);
        table.Rows.Add("b", DBNull.Value);
        table.AcceptChanges();
        var grid = new SubhuDataGrid { Size = new Size(380, 200), AllowEditing = true, AllowNewRows = true, AllowDeletingRows = true };
        var name = new SubhuGridTextColumn("Name", "Name");
        var quantity = new SubhuGridNumberColumn("Quantity", "Quantity");
        grid.Columns.Add(name);
        grid.Columns.Add(quantity);
        grid.Columns.Add(new SubhuGridNumberColumn("Double", "Double"));
        grid.DataSource = table;
        grid.RowDeleting += (_, e) => e.AskUser = false;
        var other = new SubhuTextBox();
        using var form = Show(grid, other);
        other.Location = new Point(10, 400);
        var view = ViewOf(grid);
        grid.Focus();
        AreEqual(("1", "", "2"), ((string)view[1, 0].Value!, (string)view[1, 1].Value!, (string)view[2, 0].Value!), "values");
        view.CurrentCell = view[1, 1];
        TypeKeys(Keys.D4);
        WindowDriver.Press(Keys.Enter);
        AreEqual((4, "8", new Point(0, 2)), ((int)table.Rows[1][1], (string)view[2, 1].Value!, view.CurrentCellAddress), "changed and calculated by the table");
        TypeKeys(Keys.C);
        WindowDriver.Press(Keys.Enter);
        WindowDriver.Press(Keys.Enter);
        AreEqual((3, "c"), (table.Rows.Count, (string)table.Rows[2][0]), "a new row is added when it is left");

        view.CurrentCell = view[1, 3];
        TypeKeys(Keys.D7);
        WindowDriver.Press(Keys.Enter);
        AreEqual((3, 3), (table.Rows.Count, view.CurrentCellAddress.Y), "a row without its name cannot be left");
        IsTrue(grid.ActiveError.Length > 0 && !grid.ValidateInput(), "and shows why");
        view.CurrentCell = view[0, 3];
        TypeKeys(Keys.D);
        other.Focus();
        AreEqual((4, ""), (table.Rows.Count, grid.ActiveError), "completed");

        grid.Focus();
        view.CurrentCell = view[0, 0];
        WindowDriver.Press(Keys.Control | Keys.Delete);
        AreEqual((DataRowState.Deleted, "b,c,d"), (table.Rows[0].RowState, string.Join(",", Enumerable.Range(0, grid.RowCount).Select(row => view[0, row].Value))), "removed");
        table.DefaultView.RowFilter = "Name = 'b'";
        AreEqual(3, grid.RowCount, "the default view of the application has no effect");
        Throws<ArgumentException>(() => grid.DataSource = new List<Unit>());
        AreEqual(3, grid.RowCount, "a list without the fields is refused and changes nothing");
    }

    private static void GridChanges()
    {
        BindingList<Line> lines = [new("a", 1, 2), new("b", 2, 2)];
        var (grid, _, _) = CreateGrid(lines);
        grid.AllowEditing = true;
        using var form = Show(grid);
        var view = ViewOf(grid);
        for (var index = 0; index < 2000; index++)
        {
            lines.Insert(0, new Line("n" + index, index, 1));
        }

        AreEqual(2002, grid.RowCount, "added rows are there at once");
        Application.DoEvents();
        grid.SelectItem(lines[2000]);
        view.CurrentCell = view[1, view.CurrentCellAddress.Y];
        grid.Focus();
        TypeKeys(Keys.D7);
        lines.RemoveAt(0);
        Application.DoEvents();
        IsTrue(view.IsCurrentCellInEditMode, "a change elsewhere does not close the editor");
        WindowDriver.Press(Keys.Enter);
        Application.DoEvents();
        AreEqual((7m, 2001), (lines[1999].Quantity, grid.RowCount), "the value goes to the right row");
        lines.Clear();
        AreEqual((0, true), (grid.RowCount, grid.CurrentItem is null), "all rows removed");
        grid.DataSource = null;
        AreEqual(0, grid.RowCount, "no list");
        Throws<ArgumentException>(() => grid.DataSource = 5);
    }

    private static void GridList()
    {
        List<Line> lines = [new("a", 1, 2), new("b", 2, 2), new("c", 3, 2)];
        var (grid, _, _) = CreateGrid(lines);
        var after = new SubhuTextBox();
        using var form = Show(grid, after);
        after.Location = new Point(10, 400);
        var view = ViewOf(grid);
        List<object> opened = [];
        var changes = 0;
        grid.RowActivated += (_, e) => opened.Add(e.Item);
        grid.CurrentItemChanged += (_, _) => changes++;
        grid.Focus();
        WindowDriver.Press(Keys.Down);
        WindowDriver.Press(Keys.Enter);
        IsTrue(opened is [Line { Name: "b" }] && changes == 1, "Enter opens the current row");
        WindowDriver.Press(Keys.Tab);
        IsTrue(after.ContainsFocus, "Tab leaves the list");
        grid.MultiSelect = true;
        view.SelectAll();
        AreEqual(3, grid.SelectedItems.Count, "several rows");
        grid.SelectItem(lines[2]);
        IsTrue(grid.SelectedItems is [Line { Name: "c" }], "one row");
    }

    private static void GridColumns()
    {
        var (grid, name, quantity) = CreateGrid([new("a", 1, 2)]);
        using var form = Show(grid);
        var view = ViewOf(grid);
        view.Columns[1].Width = 77;
        AreEqual(77 * 96 / grid.DeviceDpi, quantity.Width, "the user changes a width");
        name.IsVisible = false;
        AreEqual(1, view.CurrentCellAddress.X, "the current cell leaves a hidden column");
        name.IsVisible = true;
        name.FillsSpace = true;
        IsTrue(view.Columns[0].Width > 200, "fills the space");
        view.Columns[1].DisplayIndex = 0;
        AreEqual("1.00", view[1, 0].Value, "a moved column keeps its values");
        quantity.Total = SubhuGridTotal.Sum;
        grid.SortBy(quantity);
        grid.Columns.Remove(quantity);
        AreEqual((1, 1), (view.ColumnCount, grid.RowCount), "removed");
        grid.Columns.Insert(0, quantity);
        AreEqual("1.00", view[0, 0].Value, "added again");
        Throws<ArgumentException>(() => grid.Columns.Add(new SubhuGridTextColumn("X", "Missing")));
        AreEqual((2, 2), (grid.Columns.Count, view.ColumnCount), "a wrong column is not added");
        grid.Columns.Clear();
        AreEqual(0, view.RowCount, "no columns");
    }

    private static void GridSpeed()
    {
        var random = new Random(1);
        var lines = Enumerable.Range(0, 100_000).Select(index => new Line("Item " + random.Next(50_000), random.Next(10_000) / 100m, 1)).ToList();
        var (grid, name, quantity) = CreateGrid(lines);
        quantity.Total = SubhuGridTotal.Sum;
        grid.ShowFilterRow = true;
        using var form = Show(grid);

        // Generous limits, because other checks run at the same time.
        Measure("show", 1500, grid.RefreshRows);
        Measure("sort", 3000, () => grid.SortBy(name));
        Measure("filter", 1500, () => name.FilterText = "99");
        IsTrue(grid.RowCount is > 0 and < 100_000, "filtered");
        Measure("clear the filter", 3000, grid.ClearFilters);
        Measure("total", 1000, () => grid.GetTotal(quantity));
        Measure("go to the last row", 1000, () => grid.SelectItem(lines[^1]));

        static void Measure(string what, int limit, Action action)
        {
            var clock = Stopwatch.StartNew();
            action();
            Application.DoEvents();
            Console.WriteLine($"      {what}: {clock.ElapsedMilliseconds} ms");
            IsTrue(clock.ElapsedMilliseconds < limit, $"{what} took {clock.ElapsedMilliseconds} ms");
        }
    }

    private static (SubhuDataGrid Grid, SubhuGridTextColumn Name, SubhuGridNumberColumn Quantity) CreateGrid(IList<Line> lines)
    {
        var grid = new SubhuDataGrid { Size = new Size(380, 300), DataSource = lines };
        var name = new SubhuGridTextColumn("Name", nameof(Line.Name)) { Width = 100 };
        var quantity = new SubhuGridNumberColumn("Quantity", nameof(Line.Quantity)) { DecimalPlaces = 2, Width = 90 };
        grid.Columns.Add(name);
        grid.Columns.Add(quantity);
        return (grid, name, quantity);
    }

    private static DataGridView ViewOf(SubhuDataGrid grid) => grid.Controls.OfType<DataGridView>().Single();

    private static string Names(SubhuDataGrid grid) =>
        string.Join(",", Enumerable.Range(0, grid.RowCount).Select(row => ViewOf(grid)[0, row].Value));

    private sealed class Line(string name, decimal? quantity, decimal rate)
    {
        public Line()
            : this("", null, 0)
        {
        }

        public string Name { get; set; } = name;

        public decimal? Quantity { get; set; } = quantity;

        public decimal Rate { get; set; } = rate;

        public DateOnly? Date { get; set; }

        public bool IsActive { get; set; }

        public int CustomerId { get; set; }

        public string CustomerName { get; set; } = "";

        public int? UnitId { get; set; }

        public int Strict
        {
            get;
            set => field = value == 13 ? throw new ArgumentException("No 13") : value;
        } = 5;

        // Equal contents are equal rows, which must not confuse the grid.
        public override bool Equals(object? obj) => obj is Line other && other.Name == Name && other.Quantity == Quantity;

        public override int GetHashCode() => 0;
    }
}
