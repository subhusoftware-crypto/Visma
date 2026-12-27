# Data grid for Windows Forms

`SubhuDataGrid` shows long lists and is made for entering lines from the keyboard. It is in its own package:

```powershell
dotnet add package Subhu.UI.WinForms.Grid --prerelease
```

It needs the same version of `Subhu.UI.WinForms`. The types are in the namespace `Subhu.UI.WinForms`.

## A list

```csharp
var grid = new SubhuDataGrid { ShowFilterRow = true, Dock = DockStyle.Fill, AccessibleName = "Invoices" };
grid.Columns.Add(new SubhuGridTextColumn("Customer", nameof(Invoice.Customer)) { FillsSpace = true });
grid.Columns.Add(new SubhuGridDateColumn("Date", nameof(Invoice.Date)));
grid.Columns.Add(new SubhuGridNumberColumn("Amount", nameof(Invoice.Amount)) { DecimalPlaces = 2, Total = SubhuGridTotal.Sum });
grid.DataSource = invoices;
grid.RowActivated += (_, e) => Open((Invoice)e.Item);
```

`RowActivated` is raised by Enter and by a double click. Other members: `CurrentItem`, `CurrentItemChanged`, `SelectItem(item)`,
`MultiSelect`, `SelectedItems`, `SortBy(column)`, `GetTotal(column)`.

## Entering lines

```csharp
var lines = new SubhuDataGrid { AllowEditing = true, AllowNewRows = true, AllowDeletingRows = true };
lines.Columns.Add(new SubhuGridLookupColumn("Item", nameof(Line.ItemId), nameof(Line.ItemName)) { Source = items, IsRequired = true });
lines.Columns.Add(new SubhuGridNumberColumn("Quantity", nameof(Line.Quantity)) { DecimalPlaces = 2, Minimum = 0 });
lines.Columns.Add(new SubhuGridNumberColumn("Rate", nameof(Line.Rate)) { DecimalPlaces = 2 });
lines.Columns.Add(new SubhuGridNumberColumn("Amount") { DecimalPlaces = 2, Total = SubhuGridTotal.Sum }
    .From((Line line) => line.Quantity * line.Rate));
lines.CellValueChanged += (_, e) =>
{
    // Copy the price of the item that was picked.
    if (e.PickedItem is Item item)
    {
        ((Line)e.Item).Rate = item.Price;
    }
};
lines.DataSource = order.Lines;
```

| Key | Effect |
|---|---|
| A character, F2, a click on the current cell | Edits the cell. A character replaces the value |
| Enter, Tab | Accepts, and goes to the next cell that can be changed. After the last one: to the next line, and to a new line |
| Shift+Enter, Shift+Tab | Goes back |
| Enter on the empty line | Leaves the grid |
| Up, Down | Accepts, and goes to the line above or below. In a choice cell they change the choice |
| Escape | Undoes the cell. On a new line that was not left yet: removes the line |
| Delete | Empties the cell |
| Ctrl+Delete | Removes the line after a question |
| F1 | Opens the search window of a lookup |
| F4, Alt+Down | Opens the list or the calendar |
| Space | Checks or clears a check box |

`RowDeleting` can cancel the removal, or replace the question with your own by clearing `AskUser`. Set `NewRowFactory` when a new
line needs start values or a constructor with parameters.

A line that is being entered keeps its place, also when the grid is sorted or filtered by the changed value.

## Validation

- Text that cannot be read, or that is out of range, stays in the cell with an error. The row keeps its last valid value.
- `IsRequired` marks an empty cell as wrong. A zero is a value, except for the key of a lookup.
- An exception from a property or a table is shown as the error of the cell.
- `ValidatingRow` is for the rules of your application:

```csharp
lines.ValidatingRow += (_, e) =>
{
    if (((Line)e.Item).Quantity == 0)
    {
        e.SetError(quantity, "Enter a quantity.");
    }
};
```

A row is checked when the user leaves it. `SubhuForm.ValidateInput()` and `SubhuValidation.Validate(container)` check all rows,
also those that a filter hides, and go to the first wrong cell. A `SubhuValidationMessage` shows the error with its line.

## Data

`DataSource` takes any list of objects, a `DataTable` or a `DataView`. For a table, a row is a `DataRowView`.

- A column names a property or a column of the table. With `From`, it uses functions, which a compiler can check.
- A field without a setter, and `From` without a second function, is read-only.
- The grid sees changes in a `BindingList<T>` or a table by itself. Change them on the UI thread. After changing a `List<T>`, call
  `RefreshRows()`.
- The grid never sorts your list. It adds and removes rows only when the user does.
- Rows must be classes if the user can change them.

## Columns

| Column | Own members |
|---|---|
| `SubhuGridTextColumn` | `MaxLength`, `CharacterCasing` |
| `SubhuGridNumberColumn` | `DecimalPlaces`, `ThousandsSeparator`, `BlankWhenZero`, `Minimum`, `Maximum` |
| `SubhuGridDateColumn` | `DateFormat` |
| `SubhuGridCheckColumn` | |
| `SubhuGridChoiceColumn` | `SetItems(source, text, value)` |
| `SubhuGridLookupColumn` | `Source`, `TextField`, `TextFrom(...)`. See [the lookup](winforms-controls.md#subhulookupbox) |

All columns have `Width`, `FillsSpace`, `IsVisible`, `Alignment`, `IsReadOnly`, `IsRequired`, `CanSort`, `CanFilter`, `FilterText` and
`Total`. The user can resize and move columns, and hide them with a right click on a title.

## Sorting, filters and totals

- A click on a title sorts, a second click reverses. Ctrl+click adds a column.
- A text filter finds a part of the text. Numbers and dates also take `>100`, `<=5`, `<>0`, `10..20`, `..20` and `10..`. Dates are typed in
  the format of the current culture.
- Totals are for the rows that are shown: `Sum`, `Count`, `Average`, `Minimum` or `Maximum`.

## Limits

- All rows are in memory. The target is up to about 100,000 rows.
- There is no grouping, frozen column, detail row, saved layout, printing or export yet.
- Columns are added in code, not in the designer.
