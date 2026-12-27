# Roadmap

A phase starts when the one before it is released and in use. There are no dates. A control moves forward when an
application needs it, not to match the list of another vendor.

**Cost** is the effort to build a control and keep it working on all platforms, compared with the other controls here:
S (small) to XL (a product of its own).

## Phase 1: foundation (0.1 to 1.0)

Built in 0.1.0-preview.1, for Windows Forms, Blazor, ASP.NET Core and Angular:

| Control | Cost |
|---|---|
| Text box, text area | S |
| Masked text box | M |
| Numeric box | M |
| Date picker, time picker | M |
| Combo box, autocomplete | L |
| List box | S |
| Check box, radio button or group, toggle switch | S |
| Button, split button | S |
| Label, validation message, badge, progress bar | S |
| Password box, panel, group box, Enter navigation, focus color (Windows Forms only) | S |
| Tooltip, dialog, toast | M |
| Design tokens, density, keyboard, localization, right-to-left | M |

Before 1.0:

- Check the name in trademark registers and choose the nuget.org owner. See [Packaging](packaging.md#publish).
- Edit values in the Properties window of Visual Studio, and test the designer with .NET 11 (Windows Forms).
- Test with Narrator and NVDA, and at 150% and 200% scaling on more than one screen.
- Test the web suites in Firefox and Safari. Only a Chromium browser has been used.
- Remove the light scroll bars of the dark palette in Windows Forms, also without `SetColorMode`.
- Use the packages in one real screen on each platform, then freeze the API.

**Depends on:** .NET 10 and 11 and, for its suite, Angular 22. **Main risk:** an API that is hard to change later. The preview versions exist to find
such mistakes.

## Phase 2: application frame (1.x)

| Control | Cost | Notes |
|---|---|---|
| Lookup editor with F1 and a data provider | M | Done for Windows Forms |
| Base form with palette background and validation | M | Done. Windows Forms only |
| Tabs | M | Done for Windows Forms |
| Menu, context menu, navigation panel | M | Menu and context menu are done for Windows Forms |
| Toolbar | M | |
| File upload | M | Web first: Windows has its own file dialog |
| Tree view | L | Needs virtual scrolling for large trees |
| Combo box with virtual scrolling and server search | M | Now all rows are rendered |
| Calendar (month view), date range | M | Also replaces the calendar popup of Windows |

**Depends on:** the phase 1 popup and keyboard code. **Main risk:** focus and overflow behavior on small screens.

## Phase 3: data grid (2.x)

| Control | Cost | Notes |
|---|---|---|
| Data grid | XL | Done for Windows Forms, in `Subhu.UI.WinForms.Grid`, on the standard `DataGridView`. A grid for the web suites is open |
| Grouping, frozen columns, saved layouts | L | After the grid is used in an application |
| Print and export of a grid | L | |
| Tree grid | L | Built on the grid, after it is stable |

First version of the grid: columns, sorting, filtering, virtual scrolling, selection and in-cell editing with the phase 1
editors. It also has totals.

**Depends on:** stable editors, and virtual scrolling from phase 2. **Main risks:** speed with many rows, accessibility of
cells, and scope. For Blazor, research first whether to build on
[QuickGrid](https://learn.microsoft.com/en-us/aspnet/core/blazor/components/quickgrid) or to write a new grid.

## Phase 4: data views

| Control | Cost | Notes |
|---|---|---|
| Charts (line, bar, pie) | XL | Own package. Compare with the open-source chart libraries before building |
| Gauges | S | With the charts |
| Scheduler | XL | Recurrence rules and time zones are most of the work |
| Dashboard layout | L | Needs charts and the grid |

**Depends on:** palette colors for data series, and the grid for dashboards. **Main risk:** good open-source chart libraries
exist. Building another needs a clear reason.

## Needs more research

These have no phase. Each can cost as much as everything above.

| Control | Question to answer first |
|---|---|
| Ribbon | Do new applications still need it, or is a toolbar enough? |
| Rich text editor | Browsers differ in how they edit. Can an existing open-source engine be wrapped, and under which license? |
| Reporting and document viewing | Rendering, printing and PDF are separate products. Is a viewer for existing PDF files enough? |
| Spreadsheet | Formula engine and file formats. Is grid export to Excel enough? |
| Diagrams | Which use case: workflow, organization chart or free drawing? |
| Maps | Map data has its own cost and license terms. |
| Other calendars, such as Bikram Sambat | Conversion tables need an official source and yearly updates. |

## Rules for every phase

- Windows Forms uses only .NET and Windows Forms from Microsoft: no third-party controls. See the
  [design](superpowers/specs/2026-12-27-own-winforms-design.md).
- A control is released on all platforms, or its page says why not.
- A control is released only with keyboard support, a screen reader name, both palettes, both densities, right-to-left layout,
  documentation and an example.
- At most one XL control is in progress at a time.
