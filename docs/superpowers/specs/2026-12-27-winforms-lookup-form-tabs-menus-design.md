# Lookup, base form, tabs and menus for Windows Forms

Date: 2026-12-27. Step 3 of [own controls for Windows Forms](2026-12-27-own-winforms-design.md), whose constraints apply. The owner
approved the step ("Start step 3"). The decisions below are the builder's.

## Lookup: `SubhuLookupBox` and `SubhuLookupSource<T>`

- F1 or the magnifier opens a modal search window next to the editor, with the typed text as the first search.
- Enter on typed text picks the only match, or the only exact match, and moves on. Otherwise it opens the window.
- Typing drops the selected key at once, so that a form can never save the key of another text. Leaving with a text that was not
  picked shows an error, unless `AllowFreeText` is set.
- The application gives a search function that returns rows, or a list in memory. The framework knows no database, table or right.
- A search that fails shows a message in the window and raises `SearchFailed`, so that the application can log it.
- A newer search cancels the older one. Enter during a search waits for the result, and picks only when there is one row.
- The window shows at most 200 rows in a plain list. Sorting and column sizing wait for the data grid.

## Base form: `SubhuForm`

- Background, text color and title bar follow the palette.
- `ValidateInput()` checks all editors, also on tab pages that are not open, and goes to the first error. `SubhuValidation.Validate`
  does the same for any container.
- `IsRequired` on editors is checked then, not while the user is still filling in the form.
- Rules of the application go in the `ValidatingInput` event, which runs first and sets `ErrorText`.
- Left out: unsaved work, translation, rights and window placement. They depend on the application.

## Tabs: `SubhuTabControl`

The standard tab control with own painting, tabs at the top. Page colors are not written into designer files.

## Menus: `SubhuMenuStrip`, `SubhuContextMenuStrip`, `SubhuToolStripRenderer`

The standard menus with a renderer. `SubhuUI.Initialize` also gives the renderer to standard menus, toolbars and status bars, so
that one application does not show two looks.
