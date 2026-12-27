# Adopt the controls in an existing application

Adopt one screen at a time. Existing controls keep working next to the new ones.

## Windows Forms

### 1. Check that it fits

- The project targets .NET 10 or later and uses DevExpress 26.2.3. Two DevExpress versions in one application do not work.
- The controls you need [exist](winforms-controls.md). There are no lookups, grids, masked editors or Bikram Sambat dates yet.

### 2. Set up the framework

Follow [Getting started](getting-started.md#windows-forms). Call `SubhuUI.Initialize` in the place where the application now sets
its skin and font, and remove those settings. If the application changes the skin later, it must do so through `Initialize`.

`Initialize` changes the whole application, also screens that you did not adopt. Look at a few of them.

### 3. Replace a control

| Before | After | Note |
|---|---|---|
| `TextEdit`, `TextBox` | `SubhuTextEdit`, or `SubhuMemoEdit` for several lines | |
| Password editor | `SubhuPasswordEdit` | Remove your own code for the eye button |
| `ButtonEdit` for files or folders | `SubhuButtonEdit` | Keep lookup editors as they are for now |
| `ComboBoxEdit`, `ComboBox` | `SubhuComboBoxEdit` | `DataSource` becomes `SetItems`, which selects nothing at first |
| `SpinEdit`, `NumericUpDown` | `SubhuSpinEdit` | `Minimum` and `Maximum` are `Properties.MinValue` and `MaxValue` |
| `DateEdit`, `DateTimePicker` | `SubhuDateEdit` | Gregorian dates only |
| `CheckEdit`, `CheckBox` | `SubhuCheckEdit` | |
| `SimpleButton`, `Button` | `SubhuButton` | |
| `LabelControl`, `Label` | `SubhuLabel` | It sizes itself to the text |
| `PanelControl`, `Panel` | `SubhuPanel` | No border |
| `GroupControl`, `GroupBox` | `SubhuGroupControl` | |

- Change the type in the designer file and keep the name, size, position, `TabIndex`, `Tag` and event handlers.
- Search the code for casts, `is` checks, `OfType<T>()`, reflection and extension methods that use the old type.
- When the replaced type is a control of your own with extra members, derive it from the new control. Then old forms keep
  working, and there is only one implementation:

  ```csharp
  public class CompanyButton : SubhuButton
  {
      // Only for old designer files. The skin ignores it.
      [Browsable(false), DefaultValue(FlatStyle.Standard)]
      public FlatStyle FlatStyle { get; set; } = FlatStyle.Standard;
  }
  ```

### 4. Keep your own rules outside

Decimal places of a company, rights, negative stock and account lookup belong to the application. The framework has no database,
session or settings file.

### 5. Check the screen

Open it in the designer. Then check tab order, Enter and Shift+Enter, access keys, shortcuts, data binding with empty values,
validation, 100% and 150% scaling, and printing or export code that reads control types.

Enter now moves on where it pressed the default button before. If the application already moves on Enter with its own code, turn
one of the two off: set `EnableKeyboardNavigation` to `false`, or remove that code.

## Blazor

1. Add the package. If the solution uses package source mapping, map the source:

   ```xml
   <packageSourceMapping>
     <packageSource key="subhu-local">
       <package pattern="Subhu.UI.*" />
     </packageSource>
   </packageSourceMapping>
   ```

2. Replace `InputText`, `InputNumber`, `InputDate` and `InputCheckbox` with `SubhuTextBox`, `SubhuNumericBox`, `SubhuDatePicker`
   and `SubhuCheckBox`. Remove the separate `label` and `ValidationMessage`.
3. Check tab order, validation, empty values and the render mode.
