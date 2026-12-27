namespace Subhu.UI.WinForms.Gallery;

/// <summary>Shows every control. The form is built in code so that each example can be read from top to bottom.</summary>
internal sealed class GalleryForm : SubhuForm
{
    private readonly TableLayoutPanel _editors = CreateColumn();
    private readonly TableLayoutPanel _others = CreateColumn();

    public GalleryForm()
    {
        SuspendLayout();
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        Text = "Subhu UI for Windows Forms";
        ClientSize = new Size(980, 800);
        StartPosition = FormStartPosition.CenterScreen;

        AddEditors();
        AddOthers();

        var columns = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Padding = new Padding(6), AutoScroll = true };
        columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        columns.Controls.Add(Group("Editors", _editors), 0, 0);
        columns.Controls.Add(Group("Lists, choices and actions", _others), 1, 0);
        var tabs = new SubhuTabControl { Dock = DockStyle.Fill };
        tabs.TabPages.Add(new TabPage("Controls") { Controls = { columns } });
        tabs.TabPages.Add(CreateEntryPage());
        tabs.TabPages.Add(CreateGridPage());
        Controls.Add(tabs);

        var menu = CreateMenu();
        Controls.Add(menu);
        MainMenuStrip = menu;
        ResumeLayout(performLayout: true);
    }

    private void AddEditors()
    {
        var name = new SubhuTextBox { PlaceholderText = "Company name", ErrorText = "Enter a name." };
        name.TextChanged += (_, _) => name.ErrorText = name.Text.Length == 0 ? "Enter a name." : "";
        AddField(_editors, "&Name", name, isRequired: true);
        _editors.Controls.Add(new SubhuValidationMessage { Editor = name, Dock = DockStyle.Top });

        AddField(_editors, "N&otes", new SubhuTextArea { Height = 64, EntryShortcuts = true });
        AddField(_editors, "&Phone", new SubhuMaskedTextBox { Mask = "(000) 000-0000" });
        AddField(_editors, "&Amount", new SubhuNumericBox
        {
            DecimalPlaces = 2,
            ThousandsSeparator = true,
            Minimum = 0,
            Maximum = 1_000_000,
            Increment = 0.5m,
            Value = 1234.5m,
        });
        AddField(_editors, "D&iscount (blank when zero)", new SubhuNumericBox { DecimalPlaces = 2, BlankWhenZero = true, Value = 0 });
        AddField(_editors, "&Date", new SubhuDatePicker { Value = DateTime.Today });
        AddField(_editors, "&Time", new SubhuTimePicker { Value = new TimeOnly(9, 30) });
        AddField(_editors, "Pass&word", new SubhuPasswordBox { Text = "example" });
        AddField(_editors, "&Read-only", new SubhuTextBox { ReadOnly = true, Text = "INV-0001" });
    }

    private void AddOthers()
    {
        var units = new SubhuComboBox();
        units.SetItems(Units, unit => unit.Name, unit => unit.Id);
        units.SelectedValue = 2;
        AddField(_others, "&Unit", units);
        AddField(_others, "&City", new SubhuAutoComplete { Suggestions = Cities, PlaceholderText = "Type a few letters" });

        var list = new SubhuListBox { Height = 96 };
        list.Items.AddRange(Cities);
        list.SelectedIndex = 1;
        AddField(_others, "&List", list);

        _others.Controls.Add(Row(
            new SubhuCheckBox { Text = "Check box", Checked = true },
            new SubhuCheckBox { Text = "Mixed", ThreeState = true, CheckState = CheckState.Indeterminate }));
        _others.Controls.Add(Row(
            new SubhuRadioButton { Text = "First", Checked = true },
            new SubhuRadioButton { Text = "Second" },
            new SubhuRadioButton { Text = "Disabled", Enabled = false }));

        var dark = new SubhuToggleSwitch { Text = "Dark palette", Checked = SubhuTheme.Palette.IsDark };
        dark.CheckedChanged += (_, _) =>
            SubhuUI.Initialize(options => options.Palette = dark.Checked ? SubhuPalette.Dark : SubhuPalette.Light);
        var compact = new SubhuToggleSwitch { Text = "Compact", Checked = SubhuTheme.Density == SubhuDensity.Compact };
        compact.CheckedChanged += (_, _) => SubhuUI.Initialize(
            options => options.Density = compact.Checked ? SubhuDensity.Compact : SubhuDensity.Comfortable);
        _others.Controls.Add(Row(dark, compact));

        var status = new SubhuPanel { HasOutline = true, AutoSize = true, Dock = DockStyle.Top, Padding = new Padding(8) };
        status.Controls.Add(Row(
            new SubhuBadge { Text = "Draft" },
            new SubhuBadge { Text = "Posted", Severity = SubhuSeverity.Success },
            new SubhuBadge { Text = "Due", Severity = SubhuSeverity.Warning },
            new SubhuBadge { Text = "3", Severity = SubhuSeverity.Error }));
        _others.Controls.Add(status);

        _others.Controls.Add(new SubhuProgressBar { Value = 60, Dock = DockStyle.Top, Margin = new Padding(3, 10, 3, 6), AccessibleName = "Import" });
        _others.Controls.Add(new SubhuProgressBar { IsIndeterminate = true, Dock = DockStyle.Top, Margin = new Padding(3, 6, 3, 10), AccessibleName = "Sync" });

        var save = new SubhuButton { Text = "&Save", Kind = SubhuButtonKind.Primary, AutoSize = true };
        save.Click += (_, _) => SubhuToast.Show(this, "The entry was saved.", SubhuSeverity.Success);
        var delete = new SubhuButton { Text = "Dele&te", Kind = SubhuButtonKind.Danger, AutoSize = true };
        delete.Click += (_, _) => SubhuDialog.Show(
            this,
            "Delete this entry? You cannot undo this.",
            "Delete entry",
            SubhuSeverity.Warning,
            SubhuDialogButtons.YesNo,
            defaultResult: DialogResult.No);
        var menu = new SubhuContextMenuStrip();
        menu.Items.Add("Export to PDF", image: null, (_, _) => SubhuToast.Show(this, "The export started."));
        menu.Items.Add("Export to CSV", image: null, (_, _) => SubhuToast.Show(this, "The export failed.", SubhuSeverity.Error));
        var export = new SubhuSplitButton { Text = "E&xport", DropDownMenu = menu, AutoSize = true };
        _others.Controls.Add(Row(save, new SubhuButton { Text = "Cancel", AutoSize = true }, delete));
        _others.Controls.Add(Row(
            export,
            new SubhuButton { Text = "More", Kind = SubhuButtonKind.Subtle, AutoSize = true },
            new SubhuButton { Text = "Disabled", Enabled = false, AutoSize = true }));

        new SubhuToolTip().SetToolTip(save, "Saves the entry and keeps it open.");
    }

    /// <summary>A small entry form: the lookup, required editors and one check before saving.</summary>
    private TabPage CreateEntryPage()
    {
        var fields = CreateColumn();
        var customer = new SubhuLookupBox { IsRequired = true, PlaceholderText = "Type a part of the name, or press F1", Source = Customers };
        AddField(fields, "&Customer", customer, isRequired: true);
        fields.Controls.Add(new SubhuValidationMessage { Editor = customer, Dock = DockStyle.Top });
        var quantity = new SubhuNumericBox { IsRequired = true, Minimum = 1 };
        AddField(fields, "&Quantity", quantity, isRequired: true);
        fields.Controls.Add(new SubhuValidationMessage { Editor = quantity, Dock = DockStyle.Top });

        var save = new SubhuButton { Text = "&Save", Kind = SubhuButtonKind.Primary, AutoSize = true };
        save.Click += (_, _) =>
        {
            if (SubhuValidation.Validate(fields))
            {
                SubhuToast.Show(this, $"Saved for customer number {customer.SelectedKey}.", SubhuSeverity.Success);
            }
        };
        fields.Controls.Add(Row(save));

        var page = new TabPage("Entry with F1 lookup") { Padding = new Padding(12) };
        page.Controls.Add(Group("Order", fields));
        return page;
    }

    /// <summary>One grid as a list with filters, and one for entering the lines of an order.</summary>
    private TabPage CreateGridPage()
    {
        var random = new Random(1);
        var invoices = Enumerable.Range(1, 1000).Select(number => new Invoice(
            $"INV-{number:0000}", CustomerRows[random.Next(CustomerRows.Length)].Name, new DateOnly(2026, 1, 1).AddDays(number / 3),
            random.Next(100, 90_000) / 1.13m, random.Next(3) > 0)).ToList();
        var list = new SubhuDataGrid { ShowFilterRow = true, Dock = DockStyle.Fill, AccessibleName = "Invoices" };
        list.Columns.Add(new SubhuGridTextColumn("Number", nameof(Invoice.Number)) { Total = SubhuGridTotal.Count });
        list.Columns.Add(new SubhuGridTextColumn("Customer", nameof(Invoice.Customer)) { FillsSpace = true });
        list.Columns.Add(new SubhuGridDateColumn("Date", nameof(Invoice.Date)));
        list.Columns.Add(new SubhuGridNumberColumn("Amount", nameof(Invoice.Amount)) { DecimalPlaces = 2, Total = SubhuGridTotal.Sum, Width = 150 });
        list.Columns.Add(new SubhuGridCheckColumn("Paid", nameof(Invoice.IsPaid)));
        list.DataSource = invoices;
        list.SortBy(list.Columns[3], descending: true);
        list.RowActivated += (_, e) => SubhuToast.Show(this, $"Opened {((Invoice)e.Item).Number}.");

        var entry = new SubhuDataGrid { AllowEditing = true, AllowNewRows = true, AllowDeletingRows = true, Dock = DockStyle.Fill, AccessibleName = "Order lines" };
        var quantity = new SubhuGridNumberColumn("Quantity", nameof(OrderLine.Quantity)) { DecimalPlaces = 2, IsRequired = true };
        entry.Columns.Add(new SubhuGridLookupColumn("Customer (F1)", nameof(OrderLine.CustomerId), nameof(OrderLine.CustomerName))
        {
            Source = Customers, IsRequired = true, FillsSpace = true,
        });
        entry.Columns.Add(new SubhuGridChoiceColumn("Unit", nameof(OrderLine.UnitId)).SetItems(Units, unit => unit.Name, unit => unit.Id));
        entry.Columns.Add(quantity);
        entry.Columns.Add(new SubhuGridNumberColumn("Rate", nameof(OrderLine.Rate)) { DecimalPlaces = 2 });
        entry.Columns.Add(new SubhuGridNumberColumn("Amount") { DecimalPlaces = 2, Total = SubhuGridTotal.Sum, Width = 150 }
            .From((OrderLine line) => line.Quantity * line.Rate));
        entry.DataSource = new List<OrderLine>
        {
            new() { CustomerId = 2, CustomerName = "Everest Stores", UnitId = 1, Quantity = 12, Rate = 85.5m },
            new() { CustomerId = 3, CustomerName = "Lumbini Steel", UnitId = 3, Quantity = 0, Rate = 1240 },
        };
        entry.ValidatingRow += (_, e) =>
        {
            if (((OrderLine)e.Item).Quantity == 0)
            {
                e.SetError(quantity, "Enter a quantity.");
            }
        };

        var rows = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5 };
        rows.RowStyles.Add(new RowStyle());
        rows.RowStyles.Add(new RowStyle(SizeType.Percent, 60));
        rows.RowStyles.Add(new RowStyle());
        rows.RowStyles.Add(new RowStyle(SizeType.Percent, 40));
        rows.RowStyles.Add(new RowStyle());
        rows.Controls.Add(new SubhuLabel { Text = "&List: click a title to sort, Ctrl+F to filter, Enter to open" });
        rows.Controls.Add(list);
        rows.Controls.Add(new SubhuLabel { Text = "&Entry: Enter goes to the next cell, Ctrl+Delete removes a line" });
        rows.Controls.Add(entry);
        rows.Controls.Add(new SubhuValidationMessage { Editor = entry, Dock = DockStyle.Top });
        return new TabPage("Data grid") { Padding = new Padding(12), Controls = { rows } };
    }

    private SubhuMenuStrip CreateMenu()
    {
        var file = new ToolStripMenuItem("&File");
        file.DropDownItems.Add(new ToolStripMenuItem("&Export", image: null, (_, _) => SubhuToast.Show(this, "The export started."), Keys.Control | Keys.E));
        file.DropDownItems.Add(new ToolStripMenuItem("&Import") { Enabled = false });
        file.DropDownItems.Add(new ToolStripSeparator());
        file.DropDownItems.Add("E&xit", image: null, (_, _) => Close());
        var view = new ToolStripMenuItem("&View");
        view.DropDownItems.Add(new ToolStripMenuItem("&Status bar") { Checked = true, CheckOnClick = true });
        return new SubhuMenuStrip { Items = { file, view } };
    }

    private static SubhuGroupBox Group(string caption, Control content)
    {
        var group = new SubhuGroupBox { Text = caption, AutoSize = true, Dock = DockStyle.Top, Margin = new Padding(6) };
        group.Controls.Add(content);
        return group;
    }

    private static void AddField(TableLayoutPanel column, string caption, Control editor, bool isRequired = false)
    {
        editor.Dock = DockStyle.Top;
        editor.Margin = new Padding(3, 2, 3, 8);
        column.Controls.Add(new SubhuLabel { Text = caption, IsRequired = isRequired });
        column.Controls.Add(editor);
    }

    private static TableLayoutPanel CreateColumn() => new()
    {
        AutoSize = true,
        Dock = DockStyle.Top,
        ColumnCount = 1,
        Padding = new Padding(8),
    };

    private static FlowLayoutPanel Row(params Control[] controls)
    {
        var row = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Top };
        row.Controls.AddRange(controls);
        return row;
    }

    private static readonly string[] Cities = ["Bergen", "Bharatpur", "Biratnagar", "Birgunj", "Kathmandu", "Lalitpur", "Pokhara"];

    private static readonly Customer[] CustomerRows =
    [
        new(1, "Annapurna Traders", "Pokhara", 12500), new(2, "Everest Stores", "Kathmandu", 0),
        new(3, "Lumbini Steel", "Bhairahawa", 845.5m), new(4, "Machhapuchhre Foods", "Pokhara", 3200),
        new(5, "Rara Textiles", "Birgunj", 99.95m),
    ];

    private static SubhuLookupSource<Customer> Customers { get; } =
        new SubhuLookupSource<Customer>(CustomerRows, customer => customer.Id, customer => customer.Name) { Title = "Customers" }
            .AddColumn("Name", 220, customer => customer.Name)
            .AddColumn("City", 120, customer => customer.City)
            .AddColumn("Balance", 110, customer => customer.Balance, "N2", HorizontalAlignment.Right);

    private static readonly Unit[] Units = [new(1, "Piece"), new(2, "Box"), new(3, "Kilogram")];

    private sealed record Unit(int Id, string Name);

    private sealed record Invoice(string Number, string Customer, DateOnly Date, decimal Amount, bool IsPaid);

    private sealed class OrderLine
    {
        public int CustomerId { get; set; }

        public string CustomerName { get; set; } = "";

        public int? UnitId { get; set; }

        public decimal Quantity { get; set; }

        public decimal Rate { get; set; }
    }

    private sealed record Customer(int Id, string Name, string City, decimal Balance);
}
