namespace Subhu.UI.WinForms.Gallery;

/// <summary>Shows every control. The form is built in code so that each example can be read from top to bottom.</summary>
internal sealed class GalleryForm : Form
{
    private readonly TableLayoutPanel _editors = CreateColumn();
    private readonly TableLayoutPanel _others = CreateColumn();
    private bool _dark;
    private bool _compact;

    public GalleryForm()
    {
        SuspendLayout();
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = new Font("Segoe UI", 9.75f);
        Text = "Subhu UI for Windows Forms";
        ClientSize = new Size(860, 760);
        StartPosition = FormStartPosition.CenterScreen;

        AddEditors();
        AddOthers();

        var columns = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Padding = new Padding(12), AutoScroll = true };
        columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        columns.Controls.Add(_editors, 0, 0);
        columns.Controls.Add(_others, 1, 0);
        Controls.Add(columns);
        ApplyTheme();
        ResumeLayout(performLayout: true);
    }

    private void AddEditors()
    {
        var name = new SubhuTextBox { PlaceholderText = "Company name", ErrorText = "Enter a name." };
        name.TextChanged += (_, _) => name.ErrorText = name.Text.Length == 0 ? "Enter a name." : "";
        AddField(_editors, "&Name", name, isRequired: true);
        _editors.Controls.Add(new SubhuValidationMessage { Editor = name, Dock = DockStyle.Top });

        AddField(_editors, "N&otes", new SubhuTextArea { Height = 64 });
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
        AddField(_editors, "&Date", new SubhuDatePicker { Value = DateTime.Today });
        AddField(_editors, "&Time", new SubhuTimePicker { Value = new TimeOnly(9, 30) });
        AddField(_editors, "Pass&word", new SubhuTextBox { IsPassword = true, Text = "example" });
        AddField(_editors, "&Read-only", new SubhuTextBox { ReadOnly = true, Text = "INV-0001" });
    }

    private void AddOthers()
    {
        var units = new SubhuComboBox { DisplayMember = nameof(Unit.Name), ValueMember = nameof(Unit.Id), DataSource = Units };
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

        var dark = new SubhuToggleSwitch { Text = "Dark palette" };
        dark.CheckedChanged += (_, _) =>
        {
            _dark = dark.Checked;
            ApplyTheme();
        };
        var compact = new SubhuToggleSwitch { Text = "Compact" };
        compact.CheckedChanged += (_, _) =>
        {
            _compact = compact.Checked;
            ApplyTheme();
        };
        _others.Controls.Add(Row(dark, compact));

        _others.Controls.Add(Row(
            new SubhuBadge { Text = "Draft" },
            new SubhuBadge { Text = "Posted", Severity = SubhuSeverity.Success },
            new SubhuBadge { Text = "Due", Severity = SubhuSeverity.Warning },
            new SubhuBadge { Text = "3", Severity = SubhuSeverity.Error }));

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
        var menu = new ContextMenuStrip();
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

    private void ApplyTheme()
    {
        var palette = _dark ? SubhuPalette.Dark : SubhuPalette.Light;
        BackColor = Color.FromArgb(palette.Background.R, palette.Background.G, palette.Background.B);
        SubhuTheme.Apply(palette, _compact ? SubhuDensity.Compact : SubhuDensity.Comfortable);
        Refresh();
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
        ColumnStyles = { new ColumnStyle(SizeType.Percent, 100) },
        Padding = new Padding(8),
    };

    private static FlowLayoutPanel Row(params Control[] controls)
    {
        var row = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Top };
        row.Controls.AddRange(controls);
        return row;
    }

    private static readonly string[] Cities = ["Bergen", "Bharatpur", "Biratnagar", "Birgunj", "Kathmandu", "Lalitpur", "Pokhara"];

    private static readonly Unit[] Units = [new(1, "Piece"), new(2, "Box"), new(3, "Kilogram")];

    private sealed record Unit(int Id, string Name);
}
