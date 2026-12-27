# Data grid for Windows Forms

Date: 2026-12-27. Status: approved by the owner ("Build it"). Step 4 of
[own controls for Windows Forms](2026-12-27-own-winforms-design.md), whose constraints apply.

## Intent

One grid for the two jobs of a business application: reading long lists, and entering the lines of a document from the keyboard.

## Approaches

1. **Build on the standard `DataGridView` in virtual mode, with own painting and our editors in the cells (proposed).** Selection,
   scrolling, column resizing, clipboard and screen reader support exist already.
2. Write a grid from zero. Full control, but all of the above must be built and tested again, screen reader support above all.
3. Only give the standard grid our colors. Quick, but without filters, typed columns or our editors.

A throwaway test of approach 1 on this computer, .NET 10, eight columns:

| Rows | Open | Paint a page after a jump | Sort by text | Filter by text |
|---|---|---|---|---|
| 1,000 | 40 ms | 29 ms | 2 ms | 7 ms |
| 100,000 | 54 ms | 34 ms | 0.3 s | 0.1 s |
| 1,000,000 | 0.3 s | 39 ms | 4.2 s | 0.4 s |

`SubhuNumericBox` worked as a cell editor: it took the focus and its typed value reached the grid. Rows and cells were named for
screen readers.

## What the user gets

| Part | Behavior |
|---|---|
| Columns | Text, number, date, check box, choice, F1 lookup. Resize, reorder and hide them |
| Sorting | A click on a title sorts, a second click reverses. Ctrl+click adds a column. Numbers and dates sort as such |
| Filtering | An optional filter row under the titles. Text: contains. Numbers and dates: also `>100`, `<=5`, `10..20` |
| Entry | Typing or F2 starts editing. Enter goes to the next cell that can be edited, and from the last one to a new line. Escape undoes the cell. Ctrl+Delete removes the line after a question |
| Lists | Enter or a double click opens the row |
| Totals | A fixed line at the bottom with sum, count, average, minimum or maximum of the rows that are shown |
| Errors | A wrong value stays visible with its message. `ValidateInput()` of the form also checks the grid |

## For developers

- Own project and package, `Subhu.UI.WinForms.Grid`, that depends on `Subhu.UI.WinForms` alone. Main type: `SubhuDataGrid`.
- Columns are typed with functions, as in the lookup, or name a column of a `DataTable` or a property.
- The grid never changes the order of the application's own list. Sorting and filtering work on row numbers in the grid.
- `RowActivated`, `CellValueChanged`, `ValidatingRow` and `RowDeleting` (can be canceled) let the application add its rules.
- While lines are entered, a changed cell does not sort or filter again, so that the line does not jump away.

## Limits

- All rows are in memory. Up to about 100,000 rows is the target. Loading pages from a server comes later.
- Not in this version: grouping, merged headers, frozen columns, master and detail rows, saved layouts, printing and export to
  Excel or PDF.

## Order

1. Columns, painting, sorting, `DataTable` and lists.
2. Filter row and totals.
3. Entry: editors in cells, Enter, new and removed lines, errors.
4. Gallery page, guide, all checks.

It is done when the checks pass on both frameworks, also with 100,000 rows, and light, dark and right-to-left pictures look right.
