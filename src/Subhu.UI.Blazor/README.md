# Subhu.UI.Blazor

Themed Blazor components for .NET 10 and .NET 11: text, masked, numeric, date and time editors, combo box, autocomplete, list
box, check box, radio group, switch, buttons, badges, progress bars, tooltips, dialogs and toasts.

Add the style sheet to the `head`:

```razor
<link rel="stylesheet" href="@Assets["_content/Subhu.UI.Blazor/subhu-ui.css"]" />
```

Use the components in a page with an interactive render mode:

```razor
@using Subhu.UI
@using Subhu.UI.Blazor

<EditForm Model="_entry" OnValidSubmit="Save">
    <DataAnnotationsValidator />
    <SubhuTextBox @bind-Value="_entry.Name" Label="Name" Required="true" />
    <SubhuNumericBox @bind-Value="_entry.Amount" Label="Amount" DecimalPlaces="2" />
    <SubhuButton Type="submit" Kind="SubhuButtonKind.Primary">Save</SubhuButton>
</EditForm>
```

- Works in Interactive Server, WebAssembly and Auto. Simple editors also work in static forms.
- Editors derive from `InputBase<TValue>` and show their own validation messages.
- Colors and sizes are CSS variables. There is no script to add.
- For toasts, call `builder.Services.AddSubhuUI()` and add a `SubhuToastHost`.

Preview: the API can change until 1.0. Documentation: https://github.com/subhusoftware-crypto/Visma. License: MIT.
