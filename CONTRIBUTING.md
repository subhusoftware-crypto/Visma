# Contributing

- Write original code. Do not copy or adapt source, styles, icons, samples or documentation of DevExpress, Telerik, Kendo UI,
  Syncfusion or any other vendor, also when their license allows it. Learn from public documentation and add the link to
  [docs/research.md](docs/research.md).
- Do not add a package dependency without discussion. The WinForms package depends only on `Subhu.UI.Core`.
- Keep business rules out. A control must be useful in any application.
- Put code in `Subhu.UI.Core` only when both platforms use it.
- Give every public member an XML comment and every new control an example in `docs`.
- Check keyboard use, a screen reader name, both palettes, both densities and right-to-left layout.
- Run `./eng/validate.ps1` before you open a pull request.
