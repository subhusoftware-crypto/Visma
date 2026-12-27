# Theming

## Windows Forms

DevExpress skins paint the controls. `SubhuUI.Initialize` chooses the skin and sets a few things for the whole application:

| Option | Default | Effect |
|---|---|---|
| `Theme` | `Standard` | `Standard`: light with dark blue group captions. `Light` and `Dark`: everything follows the skin |
| `Density` | `Compact` | `Compact` or `Comfortable` skin sizes |
| `FontFamily`, `FontSize` | Bookman Old Style, 11 | The font of all controls. Segoe UI is used when the font is not installed |
| `EnableFocusAppearance` | `true` | The editor with the focus has a tinted background. Not in Windows high contrast themes |
| `EnableKeyboardNavigation` | `true` | See [Keyboard](accessibility.md#keyboard) |

The skin is WXI, with the palettes Calmness, Clearness and Darkness.

A later call keeps the settings that it does not change, and open forms follow:

```csharp
SubhuUI.Initialize(options => options.Theme = SubhuTheme.Dark);
```

- An editor with its own `Properties.AppearanceFocused` color keeps it.
- Do not set fixed colors on controls. Use `DXSkinColors`, or `SubhuButton.Kind`, so that dark themes work.
- Forms, menus and other DevExpress controls follow the skin and the font. Standard Windows Forms controls do not.
- `SubhuPalette` does not change the Windows Forms controls.

## Blazor

The Blazor suite takes its colors from a `SubhuPalette` and its sizes from a `SubhuDensity`. There are two palettes, `Light` and
`Dark`, and two densities:

| Density | Control height | Padding | Radius | Spacing |
|---|---|---|---|---|
| `Comfortable` (default) | 32 | 10 | 4 | 8 |
| `Compact` | 26 | 8 | 3 | 6 |

### Your own colors

A palette is a record, so change only what you need:

```csharp
var brand = SubhuPalette.Light with
{
    Accent = SubhuColor.Parse("#6A3FA0"),
    AccentHover = SubhuColor.Parse("#54307F"),
    AccentSubtle = SubhuColor.Parse("#EDE5F6"),
};
```

Text needs a contrast of at least 4.5 to 1. Check a pair with `brand.Accent.ContrastWith(brand.OnAccent)`.

### Use a palette

Without code, the style sheet uses the light palette. Wrap the content in a provider to change it:

```razor
<SubhuThemeProvider Palette="SubhuPalette.Dark" Density="SubhuDensity.Compact">
    @Body
</SubhuThemeProvider>
```

Providers can be nested, for example for one dark panel. You can also set the variables in your own style sheet:

```css
:root {
  --vui-accent: #6A3FA0;
  --vui-accent-hover: #54307F;
  --vui-accent-subtle: #EDE5F6;
}
```

| Group | Variables |
|---|---|
| Surfaces | `--vui-background`, `--vui-surface`, `--vui-disabled-surface` |
| Text | `--vui-text`, `--vui-text-muted`, `--vui-disabled-text`, `--vui-on-accent` |
| Lines | `--vui-border`, `--vui-border-strong` |
| Accent | `--vui-accent`, `--vui-accent-hover`, `--vui-accent-subtle` |
| Meaning | `--vui-info`, `--vui-success`, `--vui-warning`, `--vui-error` |
| Sizes | `--vui-control-height`, `--vui-padding`, `--vui-radius`, `--vui-spacing` |

A provider writes all variables on its own element, so inside a provider its palette wins over `:root`.

The styles are one static file instead of isolated CSS, because an application must be able to override them.

## Known limits

- Blazor: the browser draws the date and time popups. They follow the light or dark setting of the palette, not its colors.
