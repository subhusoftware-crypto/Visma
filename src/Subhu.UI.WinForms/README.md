# Subhu.UI.WinForms

Themed Windows Forms controls for .NET 10 and .NET 11: text, masked, numeric, date and time editors, combo box, autocomplete,
list box, check box, radio button, switch, buttons, labels, badges, progress bars, tooltips, dialogs and toasts.

```csharp
using Subhu.UI;
using Subhu.UI.WinForms;

SubhuTheme.Apply(SubhuPalette.Dark, SubhuDensity.Compact);

var amount = new SubhuNumericBox { DecimalPlaces = 2, Minimum = 0, Value = 12.5m };
var save = new SubhuButton { Text = "&Save", Kind = SubhuButtonKind.Primary };
save.Click += (_, _) => SubhuToast.Show(this, "The entry was saved.", SubhuSeverity.Success);
```

- Empty numbers, dates and times are `null`.
- Editors show an error for text they cannot read and keep the last valid value.
- Light and dark palettes, two densities, high contrast, right-to-left and replaceable texts.

Preview: the API can change until 1.0. Not yet tested in the Visual Studio designer. .NET Framework is not supported.
Documentation: https://github.com/subhusoftware-crypto/Visma. License: MIT.
