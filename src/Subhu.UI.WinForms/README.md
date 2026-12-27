# Subhu.UI.WinForms

Themed Windows Forms controls for .NET 10 and .NET 11, without third-party dependencies: text, password, masked, numeric, date and time editors, combo box, autocomplete, F1 lookup,
list box, check box, radio button, switch, buttons, panels, group boxes, tabs, menus, a base form with validation, labels, badges, progress bars, tooltips, dialogs and toasts.

```csharp
using Subhu.UI;
using Subhu.UI.WinForms;

// Once, before the first form.
SubhuUI.Initialize(options => options.Palette = SubhuPalette.Dark);

var amount = new SubhuNumericBox { DecimalPlaces = 2, Minimum = 0, Value = 12.5m };
var save = new SubhuButton { Text = "&Save", Kind = SubhuButtonKind.Primary };
save.Click += (_, _) => SubhuToast.Show(this, "The entry was saved.", SubhuSeverity.Success);
```

- Enter moves between editors, and the editor with the focus is tinted. Both can be turned off.
- Empty numbers, dates and times are `null`.
- Editors show an error for text they cannot read and keep the last valid value.
- Light and dark palettes, two densities, high contrast, right-to-left and replaceable texts.

Preview: the API can change until 1.0. The controls work in the Visual Studio Toolbox and form designer. .NET Framework is not supported.
Documentation: https://github.com/subhusoftware-crypto/Visma. License: MIT.
