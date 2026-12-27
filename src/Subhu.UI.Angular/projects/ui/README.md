# @subhu/ui-angular

Themed components for Angular 22: text, masked, numeric, date and time editors, combo box, autocomplete, lists, check boxes,
buttons, dialogs and toasts. No dependencies other than Angular.

> **Preview.** The API can change until 1.0.

Add the style sheet to `styles` in `angular.json`:

```json
"styles": ["node_modules/@subhu/ui-angular/subhu-ui.css", "src/styles.css"]
```

Use the components with a signal, Signal Forms, Reactive Forms or `ngModel`:

```html
<subhu-text-box [formField]="customer.name" label="Name" />
<subhu-numeric-box [(value)]="amount" label="Amount" decimalPlaces="2" thousandsSeparator />
<button subhuButton type="submit" kind="primary">Save</button>
```

See the [guide](https://github.com/subhusoftware-crypto/Visma/blob/main/docs/angular-controls.md). License: MIT.
