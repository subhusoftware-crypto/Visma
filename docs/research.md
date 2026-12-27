# Research

> This research led to the first version, which had its own Windows Forms controls. On 27 December 2026 they were replaced by a
> framework on DevExpress WinForms. See the [design](superpowers/specs/2026-12-27-devexpress-winforms-design.md). The Blazor suite
> still follows this page.

Read in December 2026, before and during the design. It covers what products offer and how they are delivered. No source,
styles, artwork, samples or text were taken from them. Product facts change: follow the links before you rely on them.

## Control suites

| Product | Control categories | Useful ideas | Packaging | What Subhu UI does independently | License and compatibility limits |
|---|---|---|---|---|---|
| **DevExpress WinForms** | [Grids, editors, data visualization, scheduling, navigation, office](https://docs.devexpress.com/WindowsForms/7874); [over 35 editors](https://docs.devexpress.com/WindowsForms/114580) | [Mask and validation in the editor, with an error text and icon](https://docs.devexpress.com/WindowsForms/622) | [NuGet feed](https://docs.devexpress.com/GeneralInformation/116042) or installer | Errors belong to the editor; typed text stays visible | Commercial, 30-day trial |
| **DevExpress Blazor** | [Grid, editors, layout, scheduling, reporting](https://docs.devexpress.com/Blazor/400725) | [Size modes](https://docs.devexpress.com/Blazor/401784), [themes](https://docs.devexpress.com/Blazor/404821), [accessibility pages](https://docs.devexpress.com/Blazor/404749) | [NuGet feed or installer](https://docs.devexpress.com/Blazor/405708) | Two densities from the same tokens on both platforms | Commercial. [26.2 supports .NET 10 and 11; made for interactive use, with some static rendering](https://docs.devexpress.com/Blazor/401055) |
| **Telerik UI for WinForms** | [Over 160 controls in groups by task](https://www.telerik.com/products/winforms/documentation/introduction) | Groups by task make a large suite easy to search | [One package for everything, or one for each assembly](https://www.telerik.com/products/winforms/documentation/visual-studio-integration/available-nugets) | One small package now, one package for each large control later | Commercial, 30-day trial. [.NET Framework 4.6.2 and 4.8, .NET 8 and later](https://www.telerik.com/products/winforms/documentation/installation-and-upgrades/distributions) |
| **Telerik UI for Blazor** | [Over 110 components](https://www.telerik.com/blazor-ui/documentation/introduction) | Texts can be replaced through one interface | [One package, style sheet from static assets, a root component for popups](https://www.telerik.com/blazor-ui/documentation/getting-started/workflow-details) | One hook for texts; popups need no root component | Commercial, license key. Needs interactivity |
| **Kendo UI** | [Separate suites for jQuery, Angular, React and Vue](https://www.telerik.com/kendo-ui) | A native suite for each framework, with one design | npm and CDN | Separate WinForms and Blazor suites, shared tokens | Commercial. [Kendo UI Core](https://github.com/telerik/kendo-ui-core) is a jQuery part under Apache 2.0, without grid, scheduler, charts or editor. [KendoReact has free components](https://www.telerik.com/kendo-react-ui/) under its own terms |
| **Syncfusion WinForms** | [Over 100 controls](https://help.syncfusion.com/windowsforms/overview) | Dependencies are listed for each control | [A package for each control on shared base packages](https://help.syncfusion.com/windowsforms/control-dependencies) | Same idea, limited to large controls | Commercial, [license key](https://help.syncfusion.com/common/essential-studio/licensing/overview). [.NET Framework 4.7 and later, .NET 8, 10 and 11](https://help.syncfusion.com/windowsforms/system-requirements) |
| **Syncfusion Blazor** | [Grids, charts, scheduling, editors, documents](https://blazor.syncfusion.com/documentation/introduction) | [Smaller style sheets](https://blazor.syncfusion.com/documentation/appearance/themes), [accessibility stated for each component](https://blazor.syncfusion.com/documentation/common/accessibility) | [A package for each component, or one for all, not both](https://blazor.syncfusion.com/documentation/nuget-packages) | One small style sheet with variables | Commercial, license key. The [Blazor Toolkit](https://github.com/syncfusion/blazor-toolkit) has about 20 components under MIT, without a data grid |

### What this means for the design

1. **Native suites.** No vendor gives desktop and web one API. Subhu UI shares tokens, texts and input rules only.
2. **Few packages.** Many small packages make versions hard to match. A new package needs a heavy control as its reason.
3. **Grids and schedulers are the hard part.** They are what the free suites leave out. That is a warning about cost, so the
   [roadmap](roadmap.md) puts them late.
4. **No key, installer or root component.** An open-source package can be simpler to start with than a commercial one.

The licenses above also mean that none of these products can be a dependency or a source of code here. The two open-source
ones could be, but the project stays original.

## Platform facts

### .NET

| Version | Support ends | Used here |
|---|---|---|
| .NET 8, .NET 9 | Ended on 10 November 2026 | No |
| .NET 10 (long-term) | 14 November 2028 | Yes |
| .NET 11 | 14 November 2028 | Yes |

Sources: [.NET support policy](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core),
[release data](https://github.com/dotnet/core/blob/main/release-notes/releases-index.json),
[ASP.NET Core and Blazor](https://dotnet.microsoft.com/en-us/platform/support/policy/aspnet),
[Windows versions](https://github.com/dotnet/core/blob/main/release-notes/11.0/supported-os.md).

### Windows Forms

- The .NET designer runs outside Visual Studio's process, so
  [custom designers need another SDK than on .NET Framework](https://learn.microsoft.com/en-us/dotnet/desktop/winforms/controls-design/designer-differences-framework).
  The controls use only built-in editors and need none.
- [.NET 10](https://learn.microsoft.com/en-us/dotnet/desktop/winforms/whats-new/net100) made the color mode API stable. It is the
  way to darken the standard controls.
- How Visual Studio fills the Toolbox from a package was not found in the pages read. It has to be tested.

### Blazor

- [A library component should not choose its render mode](https://learn.microsoft.com/en-us/aspnet/core/blazor/components/render-modes).
- [Package assets are served from `_content/{package id}`](https://learn.microsoft.com/en-us/aspnet/core/blazor/components/class-libraries).
- [Isolated CSS](https://learn.microsoft.com/en-us/aspnet/core/blazor/components/css-isolation) is hard for an application to
  override, so the package has one normal style sheet.
- [JavaScript modules can be loaded when needed](https://learn.microsoft.com/en-us/aspnet/core/blazor/javascript-interoperability/),
  and calls can fail when the user leaves.
- [`InputBase<TValue>`](https://learn.microsoft.com/en-us/aspnet/core/blazor/forms/input-components) connects editors to forms and
  validation.
- Found while testing: from .NET 11, static forms are validated in the browser too, and the form does not post while a field
  is invalid. An editor must give the framework a place for its message, or the user sees no reason.

### NuGet

- [Package advice](https://learn.microsoft.com/en-us/nuget/create-packages/package-authoring-best-practices): license expression,
  README, icon, symbols, Source Link.
- [Package validation](https://learn.microsoft.com/en-us/dotnet/fundamentals/apicompat/package-validation/overview) finds API
  differences between frameworks and versions.
- [Prefix reservation](https://learn.microsoft.com/en-us/nuget/nuget-org/id-prefix-reservation) protects a package name.

## The name

In December 2026 no package on nuget.org matched "Subhu", and a short web search found no software trademark with this name.
That is not a legal search: see [Packaging](packaging.md#publish).
