# ASP.NET Core tag helpers

For MVC views and Razor Pages. [Getting started](getting-started.md#aspnet-core) shows the setup, and the
[gallery project](../samples/Subhu.UI.AspNetCore.Gallery) shows all tag helpers.

## What all editors share

With `asp-for`, an editor takes its name, value, label, required mark, limits and errors from the model, as the tag helpers of
the framework do. Without a model, set `name`, `value` and `label`.

| Attribute | Meaning |
|---|---|
| `asp-for` | The property of the model |
| `name`, `value`, `id` | Used without `asp-for`, or to replace what comes from the model |
| `label` | The caption. The default is the display name of the property. |
| `help-text` | A short explanation below the editor |
| `error-text` | An error that your code sets |
| `disabled`, `readonly` | Whether the user can use or change the editor. Browsers do not post a disabled editor. |
| `required` | Whether the mark is shown. The model validates the value. |

Write `true` or `false` for these attributes: `readonly="true"`. Other attributes, such as `autofocus` or `data-*`, go to the
input element.

Always check `ModelState.IsValid` on the server. Checks in the browser only save the user time.

## Editors

| Tag | Own attributes |
|---|---|
| `subhu-text-box` | `type`, `placeholder`, `maxlength` |
| `subhu-text-area` | `rows`, `placeholder`, `maxlength` |
| `subhu-masked-text-box` | `mask`, `placeholder`, `maxlength` |
| `subhu-numeric-box` | `minimum`, `maximum`, `increment`, `decimal-places`, `thousands-separator`, `placeholder` |
| `subhu-date-picker` | `minimum`, `maximum` |
| `subhu-time-picker` | |
| `subhu-combo-box` | `items`, `placeholder`, `filter-mode`, `maximum-rows` |
| `subhu-auto-complete` | `suggestions` or `source`, `filter-mode`, `minimum-length`, `maximum-suggestions`, `placeholder` |
| `subhu-list-box` | `items`, `rows` |
| `subhu-radio-group` | `items` |
| `subhu-check-box`, `subhu-toggle-switch` | |

```cshtml
<subhu-text-box asp-for="Input.Name" />
<subhu-masked-text-box asp-for="Input.Phone" mask="(000) 000-0000" />
<subhu-numeric-box asp-for="Input.Amount" decimal-places="2" thousands-separator="true" increment="0.5m" />
<subhu-date-picker asp-for="Input.Date" minimum="new DateOnly(2020, 1, 1)" />
<subhu-combo-box asp-for="Input.UnitId" items="Model.Units" placeholder="Choose a unit" />
<subhu-auto-complete asp-for="Input.City" source="/api/cities" />
```

- `items` takes the `SelectListItem` list of the framework.
- `source` is an address of your application. The script adds the typed text as `q` and expects a JSON array of texts.
- The numeric box shows group separators and posts the number without them, in the culture of the request.
- The mask language is that of [Blazor](blazor-controls.md#subhumaskedtextbox).

## Actions and display

```cshtml
<subhu-tool-tip text="Saves the entry.">
    <subhu-button type="submit" kind="Primary">Save</subhu-button>
</subhu-tool-tip>
<subhu-split-button text="Export" id="export">
    <subhu-menu-item value="pdf">Export to PDF</subhu-menu-item>
    <subhu-menu-item href="/reports">All reports</subhu-menu-item>
</subhu-split-button>
<subhu-badge severity="Success">Posted</subhu-badge>
<subhu-progress-bar value="60" label="Import" />
```

A menu item with `href` is a link. For one with `value`, listen to the event `vui:select` and read `event.detail.value`.
`subhu-label` and `subhu-validation-message` are for editors that are not from this package.

## Dialog

```cshtml
<subhu-button kind="Danger" opens-dialog="confirm">Delete</subhu-button>
<subhu-dialog id="confirm" title="Delete entry" severity="SubhuSeverity.Warning">
    Delete this entry? You cannot undo this.
    <subhu-dialog-footer>
        <form method="post" asp-page-handler="Delete">
            <subhu-button type="submit" kind="Danger">Delete</subhu-button>
        </form>
        <subhu-button closes-dialog="true" autofocus>Cancel</subhu-button>
    </subhu-dialog-footer>
</subhu-dialog>
```

Escape closes the dialog, and focus returns to the button that opened it. `open="true"` opens it when the page loads.

## Toasts

Put `<subhu-toast-host />` in the layout. A toast survives the redirect after a post:

```csharp
TempData.AddSubhuToast("The entry was saved.", SubhuSeverity.Success);
return RedirectToPage();
```

## Script

`<subhu-scripts />` adds one JavaScript module and the texts and separators of the request culture. There is no jQuery. The module
checks the model rules of the framework in the browser (`data-val-*`), so do not add `jquery.validate` as well. Add
`formnovalidate` to a button that must post without these checks.

```js
import { enhance, openDialog, closeDialog, toast } from '/_content/Subhu.UI.AspNetCore/subhu-ui.js';

enhance(element); // after you add HTML to the page
toast('The import is ready.', 'success');
```

## Without JavaScript

Editors, buttons, badges and progress bars still work, because they are normal HTML inputs and the server validates. The combo box is
then the list of the browser. The mask, step buttons, suggestions, split button menu, dialogs and closing a toast need the script.
