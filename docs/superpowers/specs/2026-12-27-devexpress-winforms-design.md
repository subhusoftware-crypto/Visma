# DevExpress-based Subhu.UI.WinForms

Date: 2026-12-27. Status: **replaced on the same day** by [own controls for Windows Forms](2026-12-27-own-winforms-design.md). Kept for history.

## Intent

One presentation framework for all Subhu Software desktop products, so that shared control problems are solved once.
`Subhu.UI.WinForms` becomes a layer on DevExpress WinForms 26.2.3. The proven behavior comes from the controls of an existing
desktop application. `Subhu.UI.Core` and `Subhu.UI.Blazor` stay as they are.

## Approaches

1. A second package, `Subhu.UI.Dx`, beside the open suite. Keeps both, but there are two WinForms suites to maintain.
2. **Replace the open WinForms suite (chosen).** One suite with the planned names. It costs the DevExpress-free version, and
   the package can no longer go to nuget.org like the others. The old code stays in Git at commit `1f1d107`.

## Goals

- `SubhuUI.Initialize(...)`: one call at startup for skin, density, font, Enter navigation and focus color.
- Twelve controls: text, memo, password, button edit, combo box, spin, date, check, button, label, panel, group.
- No reference to any ERP project, database, session or settings store.
- Safe in the Visual Studio designer, where `Initialize` never runs.

## Not in this phase

Lookups, grids, masked input, Miti dates, validation, notifications and base forms. No empty classes for them. No
consuming application is changed. The pilot form in a real application is a separate step.

## Decisions

| Decision | Reason |
|---|---|
| One project, not four | Grid and Design assemblies have no content yet |
| DevExpress paths only in `eng/DevExpress.props` | One place to change the version. Local assemblies, no DevExpress packages |
| `IsPackable` is off for WinForms | A package cannot declare a dependency on installer assemblies, and must not contain them |
| Options apply when a control is created, not by walking forms | Forms are never restyled behind the application's back |
| Stock WinForms shims (`FlatStyle`, `UseVisualStyleBackColor`) are left out | They exist only for old designer files. They belong in an adapter in the application |
| Rules that guess from control names or captions are left out | A generic control must not depend on what an application calls its fields |
| A zero is never changed to empty | `BlankWhenZero` only changes the display |
| UI Automation stays on | Screen readers need it. Early 26.1 builds had a fault with password editors, so that editor keeps a guard |

## Done when

The solution builds without warnings, a host program checks the behavior of each control on both target frameworks, light and
dark screenshots look right, and the documentation matches the code.
