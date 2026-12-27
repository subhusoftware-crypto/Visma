# Own controls for Windows Forms

Date: 2026-12-27. Status: approved by the owner ("Start your design").

## Intent

Subhu Software owns its Windows Forms framework. It needs no DevExpress license and no other third-party controls or tools.
DevExpress and other suites are a reference for features and behavior only: no code, artwork, styles or text is taken from them.

## Approaches

1. **Restore the first suite from Git and extend it (chosen).** It is on the standard controls of Windows Forms, builds without
   warnings and has editors, lists, buttons, dialogs and toasts.
2. Write every control from zero, including text input. It gives full control of the painting, but input methods, clipboard and
   screen readers would have to be built again.
3. Keep DevExpress behind own types. It does not meet the intent.

## Order

| Step | Contents |
|---|---|
| 1. Base | Restore the suite. Remove DevExpress from the build, gallery, checks and documentation |
| 2. Carry over | One startup call, Enter navigation, focus color, password box, panel, group box, blank zeros, selection by value, case shortcuts |
| 3. ERP essentials | F1 lookup, base form with validation, tabs, menus |
| 4. Data grid | Own project. Columns, sorting, filtering, virtual scrolling, in-cell editing |

Each step ends with a clean build, checks of the behavior on both target frameworks, and light and dark pictures. Reports, charts
and Excel export are not included.

## Constraints

- Only .NET and Windows Forms from Microsoft. The `Subhu.UI.WinForms` package depends on `Subhu.UI.Core` alone.
- No reference to an ERP, database, session or settings file.
- Nothing that the framework sets at run time is written into designer files.
- UI Automation stays on.

## Decisions for step 2

| Decision | Reason |
|---|---|
| `SubhuUI.Initialize` sits on top of `SubhuTheme.Apply` | One call at startup. Applications that only want colors can still use the theme alone |
| Without `Initialize`, Enter and the focus color stay as in Windows | The package must not change an application that did not ask for it |
| The font can only change before the first window | Windows Forms has this limit. A later attempt throws and changes nothing |
| Enter moves with the rules of Tab | Validation, disabled editors and tab order work as people know them |
| `SubhuPasswordBox` replaces `SubhuTextBox.IsPassword` | One way to enter a password. Nothing has been published, so nobody is affected |
| Alt+F8 shows the password | The key that Windows uses at sign-in. The eye itself is not a tab stop |
| Group captions use the accent color | It keeps the solid caption bar and follows every palette |
| The focus color is not in `SubhuPalette` | The Blazor suite does not use it |
