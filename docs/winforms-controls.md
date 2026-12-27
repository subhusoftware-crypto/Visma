# Windows Forms controls

The controls derive from DevExpress controls, so everything in the
[DevExpress documentation](https://docs.devexpress.com/WindowsForms/114580) also works here: settings are in `Properties`, and
`EditValue` is the value to bind. This page only describes what is added. The namespace is `Subhu.UI.WinForms.Controls`.

The [gallery](../samples/Subhu.UI.WinForms.Gallery) shows all controls in one window.

| Control | Base class | Added |
|---|---|---|
| `SubhuTextEdit` | `TextEdit` | `EntryShortcuts` |
| `SubhuMemoEdit` | `MemoEdit` | `EntryShortcuts` |
| `SubhuPasswordEdit` | `ButtonEdit` | A button that shows the password, `PasswordVisible` |
| `SubhuButtonEdit` | `ButtonEdit` | Shared editor behavior only |
| `SubhuComboBoxEdit` | `ComboBoxEdit` | `SetItems`, `SelectedValue`, Space opens the list |
| `SubhuSpinEdit` | `SpinEdit` | `DecimalPlaces`, `ThousandsSeparator`, `BlankWhenZero` |
| `SubhuDateEdit` | `DateEdit` | Shared editor behavior only |
| `SubhuCheckEdit` | `CheckEdit` | Shared editor behavior only |
| `SubhuButton` | `SimpleButton` | `Kind` |
| `SubhuLabel` | `LabelControl` | `IsRequired` |
| `SubhuPanel` | `PanelControl` | No border by default |
| `SubhuGroupControl` | `GroupControl` | Dark blue caption in the `Standard` theme |

**Shared editor behavior:** Enter and Shift+Enter move between editors, and the editor with the focus is tinted (not check
boxes). [Theming](theming.md) and [Keyboard](accessibility.md#keyboard) have the details. Both need `SubhuUI.Initialize`.

## Text

```csharp
var name = new SubhuTextEdit { EntryShortcuts = true };
var notes = new SubhuMemoEdit { Height = 80 };
```

`EntryShortcuts` is off by default. It turns on Ctrl+U, Ctrl+L and Ctrl+P for upper, lower and title case, selects the text on
entry, and does not accept a space as the first character. Setting `Text` in code is not checked.

## Passwords

```csharp
var password = new SubhuPasswordEdit();
string typed = password.Text;
```

Never set `UseSystemPasswordChar`. The eye button is added when the control is shown, so the designer does not show it. A "..."
button without a `Tag` is removed.

## Numbers

```csharp
var rate = new SubhuSpinEdit { DecimalPlaces = 2, ThousandsSeparator = true };
var stock = new SubhuSpinEdit { DecimalPlaces = 3, BlankWhenZero = true };
```

- `DecimalPlaces` limits what the user sees and types. A value that your code sets is never rounded.
- `BlankWhenZero` shows a zero as empty while the editor does not have the focus. The value stays zero.
- The range is `Properties.MinValue` and `Properties.MaxValue`. When both are zero, there is no limit.

## Combo box

```csharp
var unit = new SubhuComboBoxEdit();
unit.Properties.TextEditStyle = TextEditStyles.DisableTextEditor; // pick only
unit.SetItems(units, u => u.Name, u => u.Id);
unit.SelectedValue = 2;
unit.DataBindings.Add(nameof(unit.SelectedValue), product, "UnitId", true, DataSourceUpdateMode.OnPropertyChanged);
```

`SetItems` replaces the rows and selects nothing. A `SelectedValue` that is not in the list clears the selection. An `int` finds
the same number as a `long`, and texts are compared without case. Use it for short lists: all rows are in memory.

## Dates

`SubhuDateEdit` is for Gregorian dates. An empty editor has the `EditValue` `null`. Bikram Sambat dates are not supported yet.

## Buttons

```csharp
var save = new SubhuButton { Text = "&Save", Kind = SubhuButtonKind.Primary };
```

`Kind` is `Secondary`, `Primary`, `Subtle` or `Danger`. Use one primary button on a form.

## Labels, panels and groups

```csharp
var caption = new SubhuLabel { Text = "&Name", IsRequired = true };
```

Put the label directly before its editor in the tab order, so that the access key moves to the editor. `IsRequired` only shows a
red star: your code validates the value. The star uses `ImageOptions`, so the label cannot have another image, and the designer
does not show it.

`SubhuGroupControl` leaves the caption to the skin when it has an image, HTML text or buttons, or is not at the top.
