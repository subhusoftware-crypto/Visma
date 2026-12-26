# Accessibility, keyboard and localization

## What is built in

- Both palettes have a text contrast of at least 4.5 to 1.
- Every control works with the keyboard and shows where the focus is.
- Severity is always shown with a symbol or text as well as a color.
- Errors are linked to their editor. Error messages and toasts are announced.
- Windows Forms controls use the system colors in high contrast themes.
- Layouts work from right to left.

The controls have been checked with automated keyboard and naming checks and in screenshots. They have **not** yet been
tested with NVDA, JAWS or Narrator, and no conformance level is claimed. This is on the [roadmap](roadmap.md).

## What you must do

- Give every editor a label. In Windows Forms, put a `SubhuLabel` directly before the editor in the tab order, or set
  `AccessibleName`. In Blazor, set `Label` or `aria-label`.
- Do not put information that is needed only in a tooltip.
- In a dialog about something that cannot be undone, make the safe answer the default.
- Do not use a toast for something the user must act on.

## Keyboard

| Control | Keys |
|---|---|
| Numeric box | Up and Down change the value |
| Time picker | Up and Down change the time (Blazor: the browser's keys) |
| Date picker | WinForms: F4 or Alt+Down opens the calendar, Up and Down change the day. Blazor: the browser's keys |
| Combo box | Down opens the list, Up and Down move, Enter picks, Escape closes. Blazor: typing filters |
| Autocomplete | Down opens the list, Up and Down move, Enter picks, Escape closes |
| List box | Up, Down, Home and End |
| Radio buttons | Arrow keys |
| Check box, switch | Space |
| Split button | WinForms: Down, Alt+Down or F4 opens the menu. Blazor: Tab to the arrow, then Enter. In the menu: arrow keys, Enter, Escape |
| Dialog | Tab stays inside. Escape cancels when the dialog has a Cancel or a single button. Blazor: Escape always closes |

In editors, Enter first accepts the typed value and then presses the form's default button. In an open list it only picks the
row.

## Languages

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

For right-to-left languages, set `RightToLeft` on the form, or `dir="rtl"` on an element around the Blazor components.

Dates use the Gregorian calendar. Other calendars, such as Bikram Sambat, are not supported.
