# Angular components

Standalone components for Angular 22, built with signals. They need no zone.js and no module.
[Getting started](getting-started.md#angular) shows the setup, and the
[gallery project](../src/Subhu.UI.Angular/projects/gallery) shows all components.

## Forms

Every editor works in four ways:

```html
<subhu-text-box [(value)]="name" label="Name" />
<subhu-text-box [formField]="customer.name" label="Name" />
<subhu-text-box formControlName="name" label="Name" />
<subhu-text-box [(ngModel)]="name" name="name" label="Name" />
```

These are a signal, [Signal Forms](https://angular.dev/guide/forms/signals/overview), Reactive Forms and template-driven forms.
The editor shows the errors of the form after the user leaves it, so you do not add messages to the template. While the typed
text is not a valid number, date or mask, the form is invalid and keeps the last valid value.

## What all editors share

| Input | Meaning |
|---|---|
| `value` | The value, with `valueChange` |
| `label` | The caption. Without it, set `ariaLabel`. |
| `helpText` | A short explanation below the editor |
| `errorText` | An error that your code sets |
| `inputId`, `name` | The `id` and `name` of the input element. An ID is generated when not set. |
| `disabled`, `readonly` | Whether the user can use or change the editor |
| `required` | Shows a mark. The form validates the value. Signal Forms sets it from the schema. |

`focus()` moves the focus into the editor.

## Editors

| Component | Value | Own inputs |
|---|---|---|
| `subhu-text-box` | `string` | `type`, `placeholder`, `maxLength`, `autocomplete` |
| `subhu-text-area` | `string` | `rows`, `placeholder`, `maxLength` |
| `subhu-masked-text-box` | `string` | `mask`, `placeholder` |
| `subhu-numeric-box` | `number \| null` | `min`, `max`, `increment`, `decimalPlaces`, `thousandsSeparator`, `placeholder` |
| `subhu-date-picker` | `'yyyy-MM-dd' \| null` | `min`, `max` |
| `subhu-time-picker` | `'HH:mm' \| null` | `min`, `max` |
| `subhu-combo-box` | `T \| null` | `items`, `itemText`, `itemValue`, `filterMode`, `maximumRows`, `placeholder` |
| `subhu-auto-complete` | `string` | `suggestions` or `search`, `searchDelay`, `filterMode`, `minimumLength`, `maximumSuggestions`, `placeholder`, `maxLength` |
| `subhu-list-box` | `T \| null` | `items`, `itemText`, `itemValue`, `rows` |
| `subhu-radio-group` | `T \| null` | `options` |
| `subhu-check-box`, `subhu-toggle-switch` | `boolean` | |

```html
<subhu-masked-text-box [(value)]="phone" label="Phone" mask="(000) 000-0000" />
<subhu-numeric-box [(value)]="amount" label="Amount" decimalPlaces="2" thousandsSeparator [min]="0" />
<subhu-combo-box [(value)]="unitId" label="Unit" [items]="units" [itemText]="unitName" [itemValue]="unitKey" />
<subhu-auto-complete [(value)]="city" label="City" [search]="findCities" />
```

- The text box, text area and autocomplete change the value on every key press. The numeric box, masked text box, date and time
  picker change it when the user leaves the editor.
- A JavaScript number is exact to about 15 digits. Do not calculate totals of money with it.
- Dates are text, because a JavaScript `Date` has a time zone and can move to another day.
- `itemText` and `itemValue` are functions. Keep them in a field, not in the template.
- `search` gets the typed text and an `AbortSignal`, and returns a promise.
- The mask language is that of [Blazor](blazor-controls.md#subhumaskedtextbox).

## Actions and display

```html
<subhu-tool-tip #tip text="Saves the entry.">
  <button subhuButton type="submit" kind="primary" [busy]="saving()" [attr.aria-describedby]="tip.textId()">Save</button>
</subhu-tool-tip>
<subhu-split-button [actions]="exports" (pressed)="export()">Export</subhu-split-button>
<subhu-badge severity="success">Posted</subhu-badge>
<subhu-progress-bar value="60" label="Import" />
```

`subhuButton` is for the native `button` element, so `type`, `disabled` and `(click)` work as usual. An action of a split button is
`{ text, run, disabled? }`. `label[subhuLabel]` and `subhu-validation-message` are for editors that are not from this package.

## Dialog

```html
<subhu-dialog [(open)]="confirming" heading="Delete entry" severity="warning">
  Delete this entry? You cannot undo this.
  <ng-container subhuDialogFooter>
    <button subhuButton type="button" kind="danger" (click)="delete()">Delete</button>
    <button subhuButton type="button" autofocus (click)="confirming.set(false)">Cancel</button>
  </ng-container>
</subhu-dialog>
```

Escape closes the dialog, and focus returns to the button that opened it.

## Toasts

Put one `<subhu-toast-host />` in the root component, inside `subhu-theme` if you use it:

```ts
inject(SubhuToasts).show('The entry was saved.', 'success');
```

## Theme

```html
<subhu-theme [palette]="dark() ? darkPalette : lightPalette" density="compact">...</subhu-theme>
```

`subhuLight` and `subhuDark` are the palettes. For your own colors, copy one: `{ ...subhuLight, accent: '#6A3FA0' }`. See
[Theming](theming.md).

## Languages

Numbers use the separators of `LOCALE_ID`. Replace the texts at startup:

```ts
providers: [{ provide: LOCALE_ID, useValue: 'de' }, provideSubhuTexts({ close: 'Schließen', required: 'Pflichtfeld' })]
```

## Known limits

- The components have not been tested with server-side rendering.
- The browser draws the calendar and the time list.
