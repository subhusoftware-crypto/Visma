# Theming

All suites take their colors from a `SubhuPalette` and their sizes from a `SubhuDensity`. There are two palettes, `Light` and
`Dark`, and two densities:

| Density | Control height | Padding | Radius | Spacing |
|---|---|---|---|---|
| `Comfortable` | 32 | 10 | 4 | 8 |
| `Compact` | 26 | 8 | 3 | 6 |

`Comfortable` is the default, except with `SubhuUI.Initialize`. Sizes are logical pixels. On Windows they scale with the screen's DPI.

## Your own colors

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

## Windows Forms

```csharp
ApplicationConfiguration.Initialize();
Application.SetColorMode(SystemColorMode.Dark); // for the standard controls
SubhuUI.Initialize(options => options.Palette = SubhuPalette.Dark);
```

| Option | Default | Effect |
|---|---|---|
| `Palette` | `SubhuPalette.Light` | The colors |
| `Density` | `Compact` | The sizes |
| `FontFamily`, `FontSize` | Bookman Old Style, 11 | The font of forms that do not set their own. Segoe UI is used when it is not installed |
| `EnableFocusAppearance` | `true` | The editor with the focus has a tinted background |
| `EnableKeyboardNavigation` | `true` | See [Keyboard](accessibility.md#keyboard) |

Call it on the UI thread before the first form. A later call keeps the settings that it does not change, and open forms follow.
Only the font must stay the same: Windows Forms cannot change it after the first window, so `Initialize` throws an exception.

To set only colors and sizes, call `SubhuTheme.Apply(palette, density)` instead. When Windows uses a high contrast theme,
controls use the system colors and no focus color. Derive
forms from `SubhuForm` to give them the background of the palette. Standard menus and toolbars get its colors too.

## Blazor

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

In ASP.NET Core, `<subhu-theme palette="SubhuPalette.Dark" density="Compact">` does the same, and in Angular
`<subhu-theme [palette]="dark" density="compact">`. The variables are equal in all web suites.

A provider writes all variables on its own element, so inside a provider its palette wins over `:root`.

The styles are one static file instead of isolated CSS, because an application must be able to override them.

## Known limits

- Windows Forms: the calendar popup and scroll bars are drawn by Windows and stay light with the dark palette, unless the
  application also uses `SetColorMode`.
- Web: the browser draws the date and time popups. They follow the light or dark setting of the palette, not its colors.
