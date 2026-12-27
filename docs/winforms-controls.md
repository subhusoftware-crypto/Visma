# Windows Forms controls

Every example assumes these two lines and runs inside a form:

```csharp
using Subhu.UI;
using Subhu.UI.WinForms;
```

The [gallery project](../samples/Subhu.UI.WinForms.Gallery) shows all controls in one window. The [data grid](data-grid.md) has its own package and page.

## Startup

```csharp
ApplicationConfiguration.Initialize();
SubhuUI.Initialize(options => options.Density = SubhuDensity.Compact);
Application.Run(new MainForm());
```

One call sets the palette, density, font, Enter navigation and focus color. [Theming](theming.md#windows-forms) lists the options.
The controls also work without it: Enter then presses the default button, and there is no focus color.

## What all editors share

`SubhuTextBox`, `SubhuTextArea`, `SubhuMaskedTextBox`, `SubhuNumericBox`, `SubhuDatePicker`, `SubhuTimePicker`,
`SubhuAutoComplete`, `SubhuLookupBox` and `SubhuComboBox` have two error members:

- `ErrorText` is an error that your code sets.
- `ActiveError` is the error on display: `ErrorText`, or else an error in the typed text, such as "Enter a valid date."

`IsRequired` makes an empty editor an error when the form is checked: see [Validation](#validation). A zero is a value.

Numeric, date and time editors keep the typed text until the user leaves the editor or presses Enter. Text that cannot be
read stays visible with an error, and `Value` keeps its last valid value. Call `ValidateInput()` before you save.

After `SubhuUI.Initialize`, Enter and Shift+Enter move between the controls, and the editor with the focus is tinted. See
[Keyboard](accessibility.md#keyboard).

## Text

### SubhuTextBox

```csharp
var name = new SubhuTextBox { PlaceholderText = "Company name", MaxLength = 100 };
name.TextChanged += (_, _) => name.ErrorText = name.Text.Length == 0 ? "Enter a name." : "";
```

Other members: `ReadOnly`, `CharacterCasing`, `TextAlign`, `SelectAll()`.

The hint in `PlaceholderText` stays until something is typed, also while the editor has the focus.

`EntryShortcuts` is off by default, here and on `SubhuTextArea`. It turns on Ctrl+U, Ctrl+L and Ctrl+P for upper, lower and title
case, selects the text on entry, and does not accept a typed space as the first character.

### SubhuPasswordBox

```csharp
var password = new SubhuPasswordBox { MaxLength = 64 };
string typed = password.Text;
```

The eye button or Alt+F8 shows and hides the password. In code, use `PasswordVisible`. The designer never saves the password.

### SubhuTextArea

```csharp
var notes = new SubhuTextArea { Height = 80, MaxLength = 500 };
```

`AcceptsReturn` decides whether Enter starts a new line or presses the form's default button.

### SubhuMaskedTextBox

```csharp
var phone = new SubhuMaskedTextBox { Mask = "(000) 000-0000" };
phone.Text = "9841234567";
bool filled = phone.IsComplete;
string digits = phone.UnmaskedText;
```

The mask language is that of
[MaskedTextBox](https://learn.microsoft.com/en-us/dotnet/api/system.windows.forms.maskedtextbox.mask): `0` is a digit, `L`
a letter, `A` a letter or digit. The Blazor editor uses the same language.

## Numbers, dates and times

### SubhuNumericBox

```csharp
var amount = new SubhuNumericBox
{
    DecimalPlaces = 2,
    ThousandsSeparator = true,
    Minimum = 0,
    Maximum = 1_000_000,
    Increment = 0.5m,
};
amount.ValueChanged += (_, _) => Text = $"Amount: {amount.Value}";
```

`Value` is a `decimal?`: an empty editor gives `null`, not zero. Up and Down change the value by `Increment`. A value that your
code sets is never rounded, only its text is.

`BlankWhenZero` shows a zero as empty until the user enters the editor. The value stays zero.

### SubhuDatePicker

```csharp
var due = new SubhuDatePicker { Value = DateTime.Today, Minimum = DateTime.Today };
```

`Value` is a `DateTime?`. The user can type a date in the format of the current culture, or open the calendar with F4 or
Alt+Down. `Format` changes how the date is shown.

### SubhuTimePicker

```csharp
var start = new SubhuTimePicker { Value = new TimeOnly(9, 30), StepMinutes = 15 };
```

`Value` is a `TimeOnly?`. Up and Down move by `StepMinutes`.

## Selection

### SubhuComboBox

It derives from the framework's `ComboBox`, so data binding works in the same way.

```csharp
var unit = new SubhuComboBox
{
    DisplayMember = "Name",
    ValueMember = "Id",
    DataSource = new[] { new { Id = 1, Name = "Piece" }, new { Id = 2, Name = "Box" } },
};
```

For a short list, `SetItems` needs no data source, and selects nothing at first:

```csharp
var branch = new SubhuComboBox();
branch.SetItems(branches, b => b.Name, b => b.Id);
branch.SelectedValue = 2;
branch.DataBindings.Add(nameof(branch.SelectedValue), customer, "BranchId", true, DataSourceUpdateMode.OnPropertyChanged);
```

A `SelectedValue` that is not in the list clears the selection. An `int` finds the same number as a `long`, and texts are compared
without case when no row matches exactly.

The default style is `DropDownList`, where Space opens the list. Set `DropDownStyle` to `DropDown` to let the user type, or use `SubhuAutoComplete` for
text with suggestions.

### SubhuAutoComplete

```csharp
var city = new SubhuAutoComplete
{
    Suggestions = ["Bergen", "Bharatpur", "Kathmandu"],
    FilterMode = SubhuFilterMode.Contains,
    MinimumLength = 2,
};
city.SuggestionAccepted += (_, _) => Text = city.Text;
```

Down opens the list or moves in it, Enter picks a row and Escape closes the list.

### SubhuLookupBox

For a list that is too long for a combo box, such as customers. F1 or the magnifier opens a search window. Enter on a typed text
picks the only match, or opens the window when there are several.

```csharp
var customer = new SubhuLookupBox
{
    IsRequired = true,
    Source = new SubhuLookupSource<Customer>(FindCustomersAsync, c => c.Id, c => c.Name) { Title = "Customers" }
        .AddColumn("Name", 220, c => c.Name)
        .AddColumn("Balance", 110, c => c.Balance, "N2", HorizontalAlignment.Right),
};
customer.SelectionChanged += (_, _) => Text = $"Customer: {customer.SelectedKey}";
customer.SearchFailed += (_, e) => System.Diagnostics.Trace.TraceError(e.GetException().ToString());

// A saved record:
customer.SetSelection(42, "Everest Stores");
```

`FindCustomersAsync(string text, int maximum, CancellationToken token)` is your own search, for example a database query with
parameters. It is called on the UI thread, so it must be really asynchronous. Return at most `maximum` rows; an empty text asks for
the first ones. For rows in memory, pass the collection instead of a function.

- `SelectedKey` becomes `null` as soon as the user types, so an old key is never saved with a new text.
- A text that was not picked is an error, unless `AllowFreeText` is set. `SelectedKey` is then `null`.
- `SelectedItem` is the row that the user picked. It is `null` after `SetSelection`.
- In the window, the arrow keys move in the list while the user types, Enter picks, F5 searches again and Escape closes.

### SubhuListBox

It derives from the framework's `ListBox`.

```csharp
var branches = new SubhuListBox { Height = 120 };
branches.Items.AddRange(["Bergen", "Kathmandu"]);
```

### SubhuCheckBox, SubhuRadioButton and SubhuToggleSwitch

```csharp
var taxable = new SubhuCheckBox { Text = "&Taxable", Checked = true };
var cash = new SubhuRadioButton { Text = "&Cash", Checked = true };
var credit = new SubhuRadioButton { Text = "C&redit" };
var notify = new SubhuToggleSwitch { Text = "&Notifications" };
```

Use a check box for a choice that is saved with the form, and a switch for a setting that takes effect at once.

## Actions

### SubhuButton

```csharp
var save = new SubhuButton { Text = "&Save", Kind = SubhuButtonKind.Primary, AutoSize = true };
save.Click += (_, _) => SubhuToast.Show(this, "The entry was saved.", SubhuSeverity.Success);
```

`Kind` is `Primary`, `Secondary`, `Subtle` or `Danger`. Use one primary button on a form.

### SubhuSplitButton

```csharp
var menu = new ContextMenuStrip();
menu.Items.Add("Export to PDF");
menu.Items.Add("Export to CSV");
var export = new SubhuSplitButton { Text = "E&xport", DropDownMenu = menu, AutoSize = true };
```

Down, Alt+Down and F4 open the menu.

## Forms and validation

### SubhuForm

Use it as the base class of your forms. Background, text and title bar follow the palette.

```csharp
public partial class CustomerForm : SubhuForm
```

### Validation

```csharp
ValidatingInput += (_, _) => code.ErrorText = IsUsed(code.Text) ? "The code is in use." : "";
save.Click += (_, _) =>
{
    if (ValidateInput())
    {
        Save();
    }
};
```

`ValidateInput()` checks all editors: typed text that cannot be read, `IsRequired`, and the `ErrorText` that your code sets in
`ValidatingInput`. It goes to the first error, also on a tab page that is not open. Hidden, disabled and read-only editors do not
count as missing. For a panel or a form of another class, use `SubhuValidation.Validate(container)`.

## Menus and tabs

### SubhuMenuStrip and SubhuContextMenuStrip

They derive from the standard menus and use the standard items.

```csharp
var file = new ToolStripMenuItem("&File");
file.DropDownItems.Add(new ToolStripMenuItem("&Save", null, (_, _) => Save(), Keys.Control | Keys.S));
var menu = new SubhuMenuStrip { Items = { file } };
Controls.Add(menu);
MainMenuStrip = menu;
```

`SubhuUI.Initialize` also gives standard menus, toolbars and status bars the colors of the palette. The Subhu menus use the font of
the application, the standard ones the font of Windows.

### SubhuTabControl

```csharp
var tabs = new SubhuTabControl { Dock = DockStyle.Fill };
tabs.TabPages.Add(new TabPage("General"));
tabs.TabPages.Add(new TabPage("Address"));
```

It derives from the standard `TabControl`. The tabs are always at the top.

## Containers

### SubhuPanel

```csharp
var totals = new SubhuPanel { HasOutline = true, Padding = new Padding(8) };
```

Without `HasOutline`, it looks like a standard panel. With it, the panel is a raised area with the colors of the palette.

### SubhuGroupBox

```csharp
var address = new SubhuGroupBox { Text = "Address", AutoSize = true };
```

The caption is a bar in the accent color. Without a text, there is no bar. Standard labels in a group or an outlined panel also
get the colors of the palette.

## Text and status

### SubhuLabel

```csharp
var caption = new SubhuLabel { Text = "&Name", IsRequired = true };
```

Put the label directly before its editor in the tab order. The access key then moves to the editor, and screen readers use
the label as the editor's name. `IsRequired` on a label only shows a mark. Set it on the editor too.

### SubhuValidationMessage

```csharp
var quantity = new SubhuNumericBox { Minimum = 1 };
var message = new SubhuValidationMessage { Editor = quantity, Dock = DockStyle.Top };
```

It shows the `ActiveError` of `Editor`. Without an editor, set `Text` and `Severity` yourself.

### SubhuBadge

```csharp
var status = new SubhuBadge { Text = "Posted", Severity = SubhuSeverity.Success };
```

### SubhuProgressBar

```csharp
var progress = new SubhuProgressBar { Maximum = 200, Value = 50, AccessibleName = "Import" };
var waiting = new SubhuProgressBar { IsIndeterminate = true, AccessibleName = "Sync" };
```

### SubhuToolTip

```csharp
var help = new SubhuToolTip();
help.SetToolTip(status, "The entry is in the ledger.");
```

## Dialogs and toasts

### SubhuDialog

```csharp
var answer = SubhuDialog.Show(
    this,
    "Delete this entry? You cannot undo this.",
    "Delete entry",
    SubhuSeverity.Warning,
    SubhuDialogButtons.YesNo,
    defaultResult: DialogResult.No);
if (answer == DialogResult.Yes)
{
    Close();
}
```

### SubhuToast

```csharp
SubhuToast.Show(this, "The export started.");
SubhuToast.Show(this, "The export failed.", SubhuSeverity.Error);
```

A toast never takes focus. Errors stay until the user closes them; other toasts close after six seconds.
