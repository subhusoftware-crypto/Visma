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
  `AccessibleName`. In Blazor, set `Label` or `aria-label`. In ASP.NET Core, the label comes from
  the model or from `label`. In Angular, set `label` or `ariaLabel`.
- Do not put information that is needed only in a tooltip.
- In a dialog about something that cannot be undone, make the safe answer the default.
- Do not use a toast for something the user must act on.

## Keyboard

### Windows Forms with SubhuUI.Initialize

Enter moves to the next control and Shift+Enter to the previous one, by the rules of Tab: disabled and hidden controls are
skipped, and the focus stays when validation fails. This includes check boxes, radio buttons and lists. A focused button is
pressed. Text areas start a new line, and an open list takes Enter for itself.

Enter then no longer presses the default button from an editor. To get that back for a form, such as a sign-in form, or for one
editor:

```csharp
SubhuUI.SetKeyboardNavigation(signInForm, false);
```

### All controls

"Blazor" in this table also means ASP.NET Core and Angular.

| Control | Keys |
|---|---|
| Numeric box | Up and Down change the value |
| Time picker | Up and Down change the time (Blazor: the browser's keys) |
| Date picker | WinForms: F4 or Alt+Down opens the calendar, Up and Down change the day. Blazor: the browser's keys |
| Combo box | Down opens the list, Up and Down move, Enter picks, Escape closes. Blazor: typing filters |
| Autocomplete | Down opens the list, Up and Down move, Enter picks, Escape closes |
| Combo box without typing | WinForms: Space opens and closes the list |
| Password box | WinForms: Alt+F8 shows and hides the password |
| Text box and area with `EntryShortcuts` | WinForms: Ctrl+U, Ctrl+L and Ctrl+P make upper, lower and title case |
| Lookup | WinForms: F1 opens the search window, Enter picks the only match. In the window: arrow keys, Page Up and Page Down move, Enter picks, F5 searches again, Escape closes |
| Tabs | WinForms: Ctrl+Tab and Ctrl+Shift+Tab, or Left and Right on a tab |
| Data grid | WinForms: Enter or Tab goes to the next cell that can be changed, F2 or typing edits, Escape undoes, Space checks a box, F1 opens a lookup, F4 a list or calendar, Ctrl+Delete removes a line, Ctrl+F goes to the filters. In a list, Enter opens the row and Tab leaves the grid |
| List box | Up, Down, Home and End |
| Radio buttons | Arrow keys |
| Check box, switch | Space |
| Split button | WinForms: Down, Alt+Down or F4 opens the menu. Blazor: Tab to the arrow, then Enter. In the menu: arrow keys, Enter, Escape |
| Dialog | Tab stays inside. Escape cancels when the dialog has a Cancel or a single button. Blazor: Escape always closes |

Without the navigation above, Enter first accepts the typed value and then presses the form's default button. In an open list it only picks the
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

In Angular, use `LOCALE_ID` for numbers and `provideSubhuTexts` for texts. See
[Angular components](angular-controls.md#languages).

`SubhuTextKey` lists all texts. Texts such as `OutOfRange` have placeholders (`{0}`), which a translation must keep. Your own
captions and messages are not affected.

For right-to-left languages, set `RightToLeft` on the form, or `dir="rtl"` on an element around the web components.

Dates use the Gregorian calendar. Other calendars, such as Bikram Sambat, are not supported.
