# Subhu.UI.WinForms.Grid

A data grid for Windows Forms on .NET 10 and .NET 11, for long lists and for entering lines from the keyboard. It has no third-party
dependencies.

```csharp
using Subhu.UI.WinForms;

var grid = new SubhuDataGrid { AllowEditing = true, AllowNewRows = true, AllowDeletingRows = true, Dock = DockStyle.Fill };
grid.Columns.Add(new SubhuGridTextColumn("Item", nameof(Line.Item)) { FillsSpace = true, IsRequired = true });
grid.Columns.Add(new SubhuGridNumberColumn("Quantity", nameof(Line.Quantity)) { DecimalPlaces = 2, Total = SubhuGridTotal.Sum });
grid.DataSource = lines; // a list of objects, a BindingList, a DataTable or a DataView
```

- Text, number, date, check box, choice and lookup columns.
- Sorting by several columns, a filter row and a line with totals.
- Enter goes from cell to cell and starts new lines. Wrong values stay visible with an error.
- All rows are in memory. The target is up to about 100,000 rows.

Install the same version of `Subhu.UI.WinForms`. Preview: the API can change until 1.0. The grid works in the Visual Studio form designer, but its columns are added in code.
Documentation: https://github.com/subhusoftware-crypto/Visma. License: MIT.
