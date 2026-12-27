# Adopt the controls in an existing application

Adopt one screen at a time. The packages do not change controls you already have, and work next to other suites.

## 1. Check that it fits

- The project targets .NET 10 or later. Windows Forms projects on .NET Framework cannot use the package.
- The controls you need are in the first release. See the [roadmap](roadmap.md).
- You do not rely on a feature of your present suite, such as skins, in-grid editors, layout controls or its report designer.
  Those keep their own editors.

## 2. Add the package

Follow [Getting started](getting-started.md). If the solution uses package source mapping, map the source:

```xml
<packageSourceMapping>
  <packageSource key="subhu-local">
    <package pattern="Subhu.UI.*" />
  </packageSource>
</packageSourceMapping>
```

## 3. Avoid type names that clash

The types start with `Subhu`. If your application has types with the same names, C# reports an ambiguous reference when both
namespaces are imported. Do not import `Subhu.UI.WinForms` globally. In the file that needs it, use an alias:

```csharp
using Sui = Subhu.UI.WinForms;

var name = new Sui.SubhuTextBox();
```

## 4. Replace a control

Change the field type and its creation, then the members that differ:

| Before | After | Note |
|---|---|---|
| `TextBox` | `SubhuTextBox` | It contains a text box and does not derive from it. Members such as `Lines` and `Undo` are missing. |
| `TextBox` with `Multiline` | `SubhuTextArea` | |
| Password editor | `SubhuPasswordBox` | Remove your own code for the eye button |
| `Panel`, `GroupBox` | `SubhuPanel`, `SubhuGroupBox` | |
| `MaskedTextBox` | `SubhuMaskedTextBox` | Same mask language |
| `NumericUpDown` | `SubhuNumericBox` | `Value` is `decimal?` |
| `DateTimePicker` | `SubhuDatePicker`, `SubhuTimePicker` | `Value` is nullable, so no `ShowCheckBox` |
| `ComboBox`, `ListBox`, `CheckBox`, `RadioButton`, `Button`, `Label`, `ToolTip` | The `Subhu` type | It derives from the standard type, so most code stays the same |
| `ErrorProvider` | `ErrorText` and `SubhuValidationMessage` | |
| `MessageBox` | `SubhuDialog` | |
| `InputText`, `InputNumber`, `InputDate`, `InputCheckbox` | `SubhuTextBox`, `SubhuNumericBox`, `SubhuDatePicker`, `SubhuCheckBox` | Remove the separate `label` and `ValidationMessage` |

Commercial suites often keep settings in an object such as `Properties` and have an untyped `EditValue`. Here the settings are
on the control, and `Value` is typed.

`SubhuUI.Initialize` changes the font and the Enter key of the whole application. If it already moves on Enter with its own code,
turn one of the two off: set `EnableKeyboardNavigation` to `false`, or remove that code.

## 5. Keep your own rules outside

If the application has its own editors, derive from or wrap a control in your own project.
Business rules do not belong in these packages.

## 6. Check the screen

Tab order, access keys, default button, data binding with empty values, validation, 100% and 150% scaling, and printing or
export code that reads control types.
