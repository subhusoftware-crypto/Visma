# Subhu UI

Open-source controls for Windows Forms and Blazor. Both suites share one look, one set of design tokens and one set of input
rules, and each has the API that its platform's developers expect.

> **Status: preview.** Version 0.1.0-preview.1 is not on nuget.org yet. The API can change until 1.0.

| Package | Contents | Target frameworks |
|---|---|---|
| `Subhu.UI.WinForms` | [Windows Forms controls](docs/winforms-controls.md) | `net10.0-windows`, `net11.0-windows` |
| `Subhu.UI.WinForms.Grid` | [Data grid](docs/data-grid.md) for Windows Forms | `net10.0-windows`, `net11.0-windows` |
| `Subhu.UI.Blazor` | [Blazor components](docs/blazor-controls.md) | `net10.0`, `net11.0` |
| `Subhu.UI.Core` | Design tokens, texts and input rules. The other packages install it. | `net10.0`, `net11.0` |

No third-party controls are used.

The first release has text, multiline, password, masked, numeric, date and time editors; combo box, autocomplete, lookup and list box; check
box, radio button and switch; buttons and split buttons; panels, group boxes, tabs, menus and a base form with validation (Windows Forms); labels, validation messages, badges and progress bars; tooltips,
dialogs and toasts. Windows Forms also has a data grid. A grid for Blazor, charts, schedulers and other large controls come later: see the [roadmap](docs/roadmap.md).

## Start

- [Getting started](docs/getting-started.md)
- [Adopt the controls in an existing application](docs/adoption.md)
- [Theming](docs/theming.md)
- [Accessibility, keyboard and localization](docs/accessibility.md)
- [Packaging and publishing](docs/packaging.md)
- [Research behind the design](docs/research.md)

## Build

You need Windows, the .NET 11 SDK and, for the check script, PowerShell 7.4 or later and the .NET 10 runtime.

```powershell
dotnet build Subhu.UI.slnx
dotnet run --project samples/Subhu.UI.WinForms.Gallery -f net11.0-windows
dotnet run --project samples/Subhu.UI.Blazor.Gallery -f net11.0
./eng/validate.ps1
```

## License

[MIT](LICENSE). The repository contains no source, artwork, styles or documentation of commercial control suites. See
[Contributing](CONTRIBUTING.md) for the rules that keep it so.
