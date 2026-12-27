# Accessibility, keyboard and localization

## What is built in

- Every control works with the keyboard and shows where the focus is.
- Blazor: both palettes have a text contrast of at least 4.5 to 1, severity is shown with a symbol or text as well as a color,
  errors are linked to their editor, and messages are announced. Layouts work from right to left.
- Windows Forms: DevExpress provides the names and values for screen readers. The framework leaves this support on.

Nothing has been tested with NVDA, JAWS or Narrator yet, and no conformance level is claimed. This is on the
[roadmap](roadmap.md). In Windows Forms, right-to-left layout and high contrast themes are also not tested yet.

## What you must do

- Give every editor a label. In Windows Forms, put a `SubhuLabel` directly before the editor in the tab order, or set
  `AccessibleName`. In Blazor, set `Label` or `aria-label`.
- Do not put information that is needed only in a tooltip.
- In a dialog about something that cannot be undone, make the safe answer the default.
- Do not use a toast for something the user must act on.

## Keyboard

### Windows Forms

| Where | Keys |
|---|---|
| Single-line editors, check boxes | Enter goes to the next editor, Shift+Enter to the previous one. Disabled and hidden editors are skipped. When validation fails, the focus stays |
| Memo | Enter starts a new line |
| Open list | Up and Down move, Enter picks the row and stays in the editor, Escape closes |
| Combo box without typing | Space opens and closes the list. F4 and Alt+Down also work |
| Text and memo with `EntryShortcuts` | Ctrl+U, Ctrl+L and Ctrl+P make upper, lower and title case |

Enter moves on instead of pressing the form's default button. To turn this off for one editor, set `EnterMoveNextControl` to
`false` in the constructor of the form, after `InitializeComponent`. The designer does not save this value.
The framework has no other shortcuts and no keyboard hooks. F1, Escape and command shortcuts belong to the application.

### Blazor

| Control | Keys |
|---|---|
| Numeric box | Up and Down change the value |
| Date and time picker | The browser's keys |
| Combo box | Typing filters. Down opens the list, Up and Down move, Enter picks, Escape closes |
| Autocomplete | Down opens the list, Up and Down move, Enter picks, Escape closes |
| List box | Up, Down, Home and End |
| Radio buttons | Arrow keys |
| Check box, switch | Space |
| Split button | Tab to the arrow, then Enter. In the menu: arrow keys, Enter, Escape |
| Dialog | Tab stays inside. Escape closes |

Enter first accepts the typed value and then presses the form's default button. In an open list it only picks the row.

## Languages

Texts inside the DevExpress controls come from the DevExpress satellite assemblies. The rest of this section is about Blazor.

Numbers, dates and times use `CultureInfo.CurrentCulture`. Texts inside the controls use `CultureInfo.CurrentUICulture`.
Only English texts are included now. Add others at startup:

```csharp
SubhuText.Provider = (key, culture) => (culture.TwoLetterISOLanguageName, key) switch
{
    ("ne", SubhuTextKey.Cancel) => "रद्द गर्नुहोस्",
    ("ne", SubhuTextKey.Yes) => "हो",
    ("ne", SubhuTextKey.No) => "होइन",
    _ => null, // use the built-in text
};
```

`SubhuTextKey` lists all texts. Texts such as `OutOfRange` have placeholders (`{0}`), which a translation must keep. Your own
captions and messages are not affected.

For right-to-left languages, set `dir="rtl"` on an element around the components.

Dates use the Gregorian calendar. Other calendars, such as Bikram Sambat, are not supported.
