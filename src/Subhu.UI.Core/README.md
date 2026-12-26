# Subhu.UI.Core

Design tokens, control sizes, texts and input rules shared by the Subhu UI control suites. It has no controls and no
dependencies.

You normally install one of these instead, and they bring this package:

- `Subhu.UI.WinForms` for Windows Forms
- `Subhu.UI.Blazor` for Blazor

```csharp
using Subhu.UI;

var brand = SubhuPalette.Light with { Accent = SubhuColor.Parse("#6A3FA0") };
double contrast = brand.Accent.ContrastWith(brand.OnAccent);
string css = brand.ToCssVariables();
```

Preview: the API can change until 1.0. Documentation: https://github.com/subhusoftware-crypto/Visma. License: MIT.
