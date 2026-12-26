# Theming

Both suites take their colors from a `SubhuPalette` and their sizes from a `SubhuDensity`. There are two palettes, `Light` and
`Dark`, and two densities:

| Density | Control height | Padding | Radius | Spacing |
|---|---|---|---|---|
| `Comfortable` (default) | 32 | 10 | 4 | 8 |
| `Compact` | 26 | 8 | 3 | 6 |

Sizes are logical pixels. On Windows they scale with the screen's DPI.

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
Application.SetColorMode(SystemColorMode.Dark); // for the standard controls
SubhuTheme.Apply(SubhuPalette.Dark, SubhuDensity.Compact);
```

Call `Apply` on the UI thread. It applies to the whole application, and open forms change at once. When Windows uses a high
contrast theme, controls use the system colors instead of the palette.

Fonts are not part of the theme: controls use the font of their form.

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

A provider writes all variables on its own element, so inside a provider its palette wins over `:root`.

The styles are one static file instead of isolated CSS, because an application must be able to override them.

## Known limits

- Windows Forms: the calendar popup and scroll bars are drawn by Windows and stay light with the dark palette, unless the
  application also uses `SetColorMode`.
- Blazor: the browser draws the date and time popups. They follow the light or dark setting of the palette, not its colors.
