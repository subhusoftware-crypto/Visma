# Own Windows Forms controls, steps 1 and 2

**Goal:** a Windows Forms suite without DevExpress that keeps the behavior added on 27 December 2026.
**Spec:** [design](../specs/2026-12-27-own-winforms-design.md). Its constraints apply to every task.
**Check command:** `dotnet run --project eng/WinFormsChecks -f net11.0-windows`, then the same with `net10.0-windows`.

- [x] **1. Restore.** `src/Subhu.UI.WinForms`, the gallery and `validate.ps1` from `1f1d107`. Remove `eng/DevExpress.props`.
  Check: no file under `src`, `samples` or `eng` names DevExpress.
- [x] **2. Checks.** Rewrite `eng/WinFormsChecks` for the own controls: designer code, startup, navigation, focus color, shortcuts,
  numbers, combo box, password, containers, memory.
- [x] **3. Startup.** `SubhuUI.Initialize(Action<SubhuUiOptions>?)`, `SubhuUI.IsInitialized`, `SubhuUI.Options`.
  `SubhuUiOptions`: `Palette`, `Density`, `FontFamily`, `FontSize`, `EnableKeyboardNavigation`, `EnableFocusAppearance`.
- [x] **4. Behavior.** `EnterNavigation.TryMove(Control, Keys)` for all inputs, `ThemeColors.EditorSurface(bool focused)`,
  `EntryShortcuts` on `SubhuTextBox` and `SubhuTextArea`.
- [x] **5. Editors.** `SubhuPasswordBox` with `PasswordVisible`, `SubhuNumericBox.BlankWhenZero`, `SubhuComboBox.SetItems` and a
  `SelectedValue` that compares numbers and texts loosely, Space opens the list.
- [x] **6. Containers.** `SubhuPanel` with `HasOutline`, `SubhuGroupBox`.
- [x] **7. Finish.** Gallery, documentation, `validate.ps1`, light and dark pictures in both densities.

**Cases to check:** a data-bound combo box with an unknown value, a zero that is typed, a failed validation on Enter, a second
`Initialize` with another font, colors that leak into designer code.
