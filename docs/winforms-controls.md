# Windows Forms controls

Every example assumes these two lines and runs inside a form:

```csharp
using Subhu.UI;
using Subhu.UI.WinForms;
```

The [gallery project](../samples/Subhu.UI.WinForms.Gallery) shows all controls in one window.

## What all editors share

`SubhuTextBox`, `SubhuTextArea`, `SubhuMaskedTextBox`, `SubhuNumericBox`, `SubhuDatePicker`, `SubhuTimePicker`,
`SubhuAutoComplete` and `SubhuComboBox` have two error members:

- `ErrorText` is an error that your code sets.
- `ActiveError` is the error on display: `ErrorText`, or else an error in the typed text, such as "Enter a valid date."

Numeric, date and time editors keep the typed text until the user leaves the editor or presses Enter. Text that cannot be
read stays visible with an error, and `Value` keeps its last valid value. Check `ActiveError` before you save.

## Text

### SubhuTextBox

```csharp
var name = new SubhuTextBox { PlaceholderText = "Company name", MaxLength = 100 };
name.TextChanged += (_, _) => name.ErrorText = name.Text.Length == 0 ? "Enter a name." : "";

var password = new SubhuTextBox { IsPassword = true };
```

Other members: `ReadOnly`, `CharacterCasing`, `TextAlign`, `SelectAll()`.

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

`Value` is a `decimal?`: an empty editor gives `null`, not zero. Up and Down change the value by `Increment`.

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

The default style is `DropDownList`. Set `DropDownStyle` to `DropDown` to let the user type, or use `SubhuAutoComplete` for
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

## Text and status

### SubhuLabel

```csharp
var caption = new SubhuLabel { Text = "&Name", IsRequired = true };
```

Put the label directly before its editor in the tab order. The access key then moves to the editor, and screen readers use
the label as the editor's name. `IsRequired` only shows a mark: your code validates the value.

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
