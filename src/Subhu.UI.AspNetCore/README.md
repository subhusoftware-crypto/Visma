# Subhu.UI.AspNetCore

Tag helpers for ASP.NET Core MVC and Razor Pages: text, masked, numeric, date and time editors, combo box, autocomplete, lists,
check boxes, buttons, dialogs and toasts. No third-party controls and no jQuery.

> **Preview.** The API can change until 1.0.

Add this line to `_ViewImports.cshtml`:

```cshtml
@addTagHelper *, Subhu.UI.AspNetCore
```

Add the style sheet and the script to the layout:

```cshtml
<link rel="stylesheet" href="~/_content/Subhu.UI.AspNetCore/subhu-ui.css" />
...
<subhu-toast-host />
<subhu-scripts />
```

Use the editors in a form:

```cshtml
<form method="post">
    <subhu-text-box asp-for="Input.Name" />
    <subhu-numeric-box asp-for="Input.Amount" decimal-places="2" thousands-separator="true" />
    <subhu-button type="submit" kind="Primary">Save</subhu-button>
</form>
```

The label, required mark, limits and errors come from the model. Editors work without JavaScript; the script adds search, masks,
steps and validation in the browser.

See the [guide](https://github.com/subhusoftware-crypto/Visma/blob/main/docs/aspnetcore-controls.md).
