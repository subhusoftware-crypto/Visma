# Roadmap

A phase starts when the one before it is released and in use. There are no dates. A control moves forward when an
application needs it, not to match the list of another vendor.

**Cost** is the effort to build a Blazor control and keep it working, compared with the other controls here:
S (small) to XL (a product of its own).

## Windows Forms

Built on DevExpress. A control is added when an application needs behavior that DevExpress does not have, or a safe place for a
shared workaround.

| Phase | Contents | State |
|---|---|---|
| 1. Foundation | Setup, theme, font, density, DevExpress references | Done |
| 2. Essential controls | The [twelve controls](winforms-controls.md) | Done. Not yet tried in the Visual Studio designer |
| 3. Pilot | One low-risk master form of a real application | Next. The application must be chosen |
| 4. Lookups and editors | F1 lookup with a data provider, currency and quantity rules, Bikram Sambat dates with the application's conversion | |
| 5. Forms and messages | Flicker-free base form, validation, toasts, dialogs, busy indicator | |
| 6. Grids | Listing, lookup and report grids. Transaction grids only after a risk review | `Subhu.UI.Grid` |
| 7. Migration | Module by module | |
| 8. Stabilization | Scaling, memory, screen readers, distribution | |

**Open checks:** the Visual Studio designer and Toolbox, scaling above 100% and on several screens, right-to-left layout, high
contrast themes, and screen readers.

## Blazor

### Phase 1: foundation (0.1 to 1.0)

Built in 0.1.0-preview.1: editors, lists, buttons, messages, tooltips, dialogs, toasts, design tokens, density, keyboard,
localization and right-to-left layout.

Before 1.0:

- Check the name in trademark registers and choose the nuget.org owner. See [Packaging](packaging.md#publish).
- Test with Narrator and NVDA, and in Firefox and Safari. Only a Chromium browser has been used.
- Use the package in one real screen, then freeze the API.

### Phase 2: application frame (1.x)

| Control | Cost | Notes |
|---|---|---|
| Tabs | M | |
| Menu, context menu, navigation panel | M | |
| Toolbar | M | |
| File upload | M | |
| Tree view | L | Needs virtual scrolling for large trees |
| Combo box with virtual scrolling and server search | M | Now all rows are rendered |
| Calendar (month view), date range | M | |

**Depends on:** the phase 1 popup and keyboard code. **Main risk:** focus and overflow behavior on small screens.

### Phase 3: data grid (2.x)

| Control | Cost | Notes |
|---|---|---|
| Data grid | XL | Own package, `Subhu.UI.Blazor.Grid` |
| Tree grid | L | Built on the grid, after it is stable |

First version of the grid: columns, sorting, filtering, virtual scrolling, selection and in-cell editing with the phase 1
editors. Grouping, summaries, frozen columns and export come after that.

**Depends on:** stable editors, and virtual scrolling from phase 2. **Main risks:** speed with many rows, accessibility of
cells, and scope. Research first whether to build on
[QuickGrid](https://learn.microsoft.com/en-us/aspnet/core/blazor/components/quickgrid) or to write a new grid.

### Phase 4: data views

| Control | Cost | Notes |
|---|---|---|
| Charts (line, bar, pie) | XL | Own package. Compare with the open-source chart libraries before building |
| Gauges | S | With the charts |
| Scheduler | XL | Recurrence rules and time zones are most of the work |
| Dashboard layout | L | Needs charts and the grid |

**Depends on:** palette colors for data series, and the grid for dashboards. **Main risk:** good open-source chart libraries
exist. Building another needs a clear reason.

### Needs more research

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

- A control is released only with keyboard support, a screen reader name, all themes, both densities,
  documentation and an example.
- At most one XL control is in progress at a time.
