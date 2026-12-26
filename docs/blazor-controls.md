# Blazor components

Add these lines to `_Imports.razor`:

```razor
@using Subhu.UI
@using Subhu.UI.Blazor
```

The [gallery project](../samples/Subhu.UI.Blazor.Gallery) shows all components in each render mode.

## What all editors share

Editors derive from the framework's `InputBase<TValue>`. They work with `@bind-Value`, `EditForm` and data annotations, and
show their own validation messages, so you do not add `ValidationMessage`.

| Parameter | Meaning |
|---|---|
| `Label` | The caption. Without it, pass `aria-label`. |
| `HelpText` | A short explanation below the editor. |
| `ErrorText` | An error that your code sets. |
| `Id` | The `id` of the input. It is generated when not set. |
| `Disabled`, `ReadOnly` | Whether the user can use or change the editor. |
| `Required` | Shows a mark. The model validates the value. |

Other attributes, such as `autofocus` or `data-*`, go to the input element.

## Text

### SubhuTextBox

```razor
<SubhuTextBox @bind-Value="_name" Label="Name" Placeholder="Company name" MaxLength="100" Required="true" />
<SubhuTextBox @bind-Value="_password" Label="Password" Type="password" />

@code {
    private string? _name;
    private string? _password;
}
```

The value changes when the user leaves the editor. Set `Immediate="true"` to change it on every key press.

### SubhuTextArea

```razor
<SubhuTextArea @bind-Value="_notes" Label="Notes" Rows="4" MaxLength="500" />

@code { private string? _notes; }
```

### SubhuMaskedTextBox

```razor
<SubhuMaskedTextBox @bind-Value="_phone" Label="Phone" Mask="(000) 000-0000" />

@code { private string? _phone; }
```

The mask language is that of
[MaskedTextProvider](https://learn.microsoft.com/en-us/dotnet/api/system.componentmodel.maskedtextprovider): `0` is a digit,
`L` a letter, `A` a letter or digit. The value includes the fixed characters.

## Numbers, dates and times

### SubhuNumericBox

```razor
<SubhuNumericBox @bind-Value="_amount" Label="Amount" DecimalPlaces="2" ThousandsSeparator="true"
                 Minimum="0" Maximum="1000000" Increment="0.5m" />

@code { private decimal? _amount; }
```

It binds to any built-in number type and its nullable form. Up and Down change the value by `Increment`.

### SubhuDatePicker

```razor
<SubhuDatePicker @bind-Value="_due" Label="Due date" Minimum="DateOnly.FromDateTime(DateTime.Today)" />

@code { private DateOnly? _due; }
```

It binds to `DateOnly`, `DateTime` and their nullable forms. It uses the browser's date input, so the browser decides the
display format and the calendar.

### SubhuTimePicker

```razor
<SubhuTimePicker @bind-Value="_start" Label="Start" />

@code { private TimeOnly? _start = new(9, 30); }
```

## Selection

### SubhuComboBox

```razor
<SubhuComboBox @bind-Value="_unitId" Label="Unit" Items="Units" ItemText="unit => unit.Name"
               ItemValue="unit => (int?)unit.Id" Placeholder="Choose a unit" />

@code {
    private static readonly Unit[] Units = [new(1, "Piece"), new(2, "Box")];
    private int? _unitId;

    private sealed record Unit(int Id, string Name);
}
```

The user can type to filter. Text that matches no item is dropped when the user leaves. Leave out `ItemValue` when the item
itself is the value.

### SubhuAutoComplete

```razor
<SubhuAutoComplete @bind-Value="_city" Label="City" SearchAsync="FindCitiesAsync" MinimumLength="2" />

@code {
    private string? _city;

    private static Task<IEnumerable<string>> FindCitiesAsync(string text, CancellationToken cancellation) =>
        Task.FromResult(new[] { "Bergen", "Kathmandu" }.Where(city => SubhuFilter.IsMatch(city, text, SubhuFilterMode.Contains)));
}
```

Use `Suggestions` instead of `SearchAsync` for a fixed list. The user can also enter other text.

### SubhuListBox

```razor
<SubhuListBox @bind-Value="_branch" Label="Branch" Items="Branches" TItem="string" TValue="string" Rows="4" />

@code {
    private static readonly string[] Branches = ["Bergen", "Kathmandu"];
    private string _branch = "Bergen";
}
```

### SubhuCheckBox and SubhuToggleSwitch

```razor
<SubhuCheckBox @bind-Value="_taxable" Label="Taxable" />
<SubhuToggleSwitch @bind-Value="_notify" Label="Notifications" />

@code {
    private bool _taxable;
    private bool _notify;
}
```

### SubhuRadioGroup

```razor
<SubhuRadioGroup @bind-Value="_payment" Label="Payment" Options="Payments" />

@code {
    private static readonly SubhuOption<string>[] Payments = [new("cash", "Cash"), new("credit", "Credit")];
    private string _payment = "cash";
}
```

## Actions

### SubhuButton

```razor
<SubhuButton Kind="SubhuButtonKind.Primary" Busy="_saving" OnClick="SaveAsync">Save</SubhuButton>

@code {
    private bool _saving;

    private async Task SaveAsync()
    {
        _saving = true;
        await Task.Delay(500);
        _saving = false;
    }
}
```

`Type` is `button` by default. Set it to `submit` in a form.

### SubhuSplitButton

```razor
<SubhuSplitButton Actions="_actions" OnClick="Export">Export</SubhuSplitButton>

@code {
    private SubhuMenuAction[] _actions = [];

    protected override void OnInitialized() => _actions =
    [
        new("Export to PDF", () => Task.CompletedTask),
        new("Export to CSV", () => Task.CompletedTask),
    ];

    private void Export() { }
}
```

## Text and status

### SubhuLabel

Editors have a `Label` parameter. Use this component for other inputs.

```razor
<SubhuLabel For="file" Required="true">Attachment</SubhuLabel>
<input id="file" type="file" />
```

### SubhuValidationMessage

```razor
<SubhuValidationMessage Text="The period is closed." Severity="SubhuSeverity.Warning" />
```

### SubhuBadge

```razor
<SubhuBadge Severity="SubhuSeverity.Success">Posted</SubhuBadge>
```

### SubhuProgressBar

```razor
<SubhuProgressBar Value="50" Maximum="200" Label="Import" />
<SubhuProgressBar IsIndeterminate="true" Label="Sync" />
```

### SubhuToolTip

```razor
<SubhuToolTip Text="Saves the entry and keeps it open." Context="tip">
    <SubhuButton aria-describedby="@tip">Save</SubhuButton>
</SubhuToolTip>
```

The tooltip opens on hover and on focus. Pass the id it provides to `aria-describedby`, so screen readers read the text.

## Dialogs and toasts

### SubhuDialog

```razor
<SubhuButton Kind="SubhuButtonKind.Danger" OnClick="() => _open = true">Delete</SubhuButton>
<SubhuDialog @bind-Open="_open" Title="Delete entry" Severity="SubhuSeverity.Warning">
    <ChildContent>Delete this entry? You cannot undo this.</ChildContent>
    <Footer>
        <SubhuButton Kind="SubhuButtonKind.Danger" OnClick="() => _open = false">Delete</SubhuButton>
        <SubhuButton autofocus OnClick="() => _open = false">Cancel</SubhuButton>
    </Footer>
</SubhuDialog>

@code { private bool _open; }
```

It uses the browser's modal `dialog` element. Escape closes it, and focus returns to the button that opened it.

### SubhuToastHost and SubhuToastService

Call `builder.Services.AddSubhuUI()` at startup and put one host in the layout:

```razor
@inject SubhuToastService Toasts

<SubhuButton OnClick="@(() => Toasts.Show("The entry was saved.", SubhuSeverity.Success))">Save</SubhuButton>
<SubhuToastHost />
```

The host needs the same interactive render mode as the component that shows the toast.

## Theme

### SubhuThemeProvider

```razor
<SubhuThemeProvider Palette="SubhuPalette.Dark" Density="SubhuDensity.Compact">
    <SubhuTextBox @bind-Value="_text" Label="Text" />
</SubhuThemeProvider>

@code { private string? _text; }
```

See [Theming](theming.md).

## Render modes

Components do not set a render mode. They take the one of the page.

| Mode | State |
|---|---|
| Interactive Server | All components work. |
| Interactive WebAssembly | All components work. |
| Interactive Auto | All components work. |
| Static server rendering | See below. |

In a static form that posts to the server, these work: text box, text area, numeric box, date and time picker, check box,
toggle switch, radio group, submit button, label, badge, progress bar and validation message. The other components need an
interactive mode. Two things differ in a static form:

- The framework fills the model without the editor. Put limits on the model with data annotations such as `[Range]`,
  because `Minimum`, `Maximum` and `Mask` are not checked.
- The numeric box has no working step buttons, so they are disabled.

From .NET 11, the framework also validates static forms in the browser. The editors show those messages.
