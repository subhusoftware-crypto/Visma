# Subhu UI

Controls for business applications on Windows Forms and Blazor. The Windows Forms framework is built on DevExpress WinForms. The
Blazor suite has no commercial dependencies.

> **Status: preview.** Version 0.1.0-preview.1 is not on nuget.org yet. The API can change until 1.0.

| Project | Contents | Target frameworks |
|---|---|---|
| `Subhu.UI.WinForms` | [Windows Forms controls on DevExpress 26.2.3](docs/winforms-controls.md). Used as a project reference, not as a package | `net10.0-windows`, `net11.0-windows` |
| `Subhu.UI.Blazor` | [Blazor components](docs/blazor-controls.md) | `net10.0`, `net11.0` |
| `Subhu.UI.Core` | Design tokens, texts and input rules that the others use. | `net10.0`, `net11.0` |

Windows Forms has twelve controls now: text, memo, password, button, combo box, number, date and check editors, buttons, labels,
panels and group boxes. Blazor has editors, lists, buttons, messages, tooltips, dialogs and toasts. What comes later is in the
[roadmap](docs/roadmap.md).

## Start

- [Getting started](docs/getting-started.md)
- [Adopt the controls in an existing application](docs/adoption.md)
- [Theming](docs/theming.md)
- [Accessibility, keyboard and localization](docs/accessibility.md)
- [Packaging and publishing](docs/packaging.md)
- [Research behind the design](docs/research.md)

## Build

You need Windows, the .NET 11 SDK, DevExpress WinForms 26.2.3 with a registered license and, for the check script, PowerShell 7.4 or later and the .NET 10 runtime.

```powershell
dotnet build Subhu.UI.slnx
dotnet run --project samples/Subhu.UI.WinForms.Gallery -f net11.0-windows
dotnet run --project samples/Subhu.UI.Blazor.Gallery -f net11.0
./eng/validate.ps1
```

## License

[MIT](LICENSE) for the code in this repository. DevExpress is not included and needs its own license, also for
`Subhu.UI.WinForms`. The repository contains no source, artwork, styles or documentation of commercial control suites. See
[Contributing](CONTRIBUTING.md) for the rules that keep it so.
