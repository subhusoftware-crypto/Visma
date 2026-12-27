# Getting started

The packages are not on nuget.org yet. Build them and use the folder as a package source:

```powershell
./eng/validate.ps1
dotnet nuget add source D:\path\to\Subhu\artifacts\packages --name subhu-local
```

The script also puts the npm package for Angular in that folder.

## Windows Forms

1. Use a project that targets `net10.0-windows` or later. .NET Framework is not supported.
2. Add the package:

   ```powershell
   dotnet add package Subhu.UI.WinForms --prerelease
   ```

3. Set up the controls in `Program.cs`, before the first form:

   ```csharp
   ApplicationConfiguration.Initialize();
   SubhuUI.Initialize();
   Application.Run(new MainForm());
   ```

   [Theming](theming.md#windows-forms) lists the options. This step can be left out.

4. Add controls to a form:

   ```csharp
   using Subhu.UI;
   using Subhu.UI.WinForms;

   var name = new SubhuTextBox { PlaceholderText = "Company name", Location = new Point(12, 36), Width = 240 };
   var save = new SubhuButton { Text = "&Save", Kind = SubhuButtonKind.Primary, Location = new Point(12, 80) };
   save.Click += (_, _) => SubhuToast.Show(this, $"Saved {name.Text}.", SubhuSeverity.Success);
   Controls.AddRange([new SubhuLabel { Text = "&Name", Location = new Point(12, 12) }, name, save]);
   ```

5. Turn on Per-Monitor V2 in the project file, so that controls are sharp on every screen:

   ```xml
   <ApplicationHighDpiMode>PerMonitorV2</ApplicationHighDpiMode>
   ```

**Designer.** The controls have standard designer attributes and use only built-in editors, so they need no designer
package. In Visual Studio 2026 Insiders with a .NET 10 project, the Toolbox lists them under the name of each package, a form with every
control opens, and a control can be placed and saved. Editing values in the Properties window has not been tried in Visual Studio.
Columns of the data grid are added in code. `eng/WinFormsChecks` checks the code that a designer writes.

**Windows versions.** The packages run where .NET 10 or .NET 11 runs. See the
[supported versions](https://github.com/dotnet/core/blob/main/release-notes/11.0/supported-os.md). So far they have been
tested on Windows 11 only.

## Blazor

1. Use a Blazor project that targets `net10.0` or later.
2. Add the package:

   ```powershell
   dotnet add package Subhu.UI.Blazor --prerelease
   ```

3. Add the style sheet to the `head` in `App.razor` (or in `index.html`, without `@Assets`, for a standalone WebAssembly app):

   ```razor
   <link rel="stylesheet" href="@Assets["_content/Subhu.UI.Blazor/subhu-ui.css"]" />
   ```

4. Add the namespaces to `_Imports.razor`:

   ```razor
   @using Subhu.UI
   @using Subhu.UI.Blazor
   ```

5. To use toasts, register the service in `Program.cs`. An app with a server and a client project does this in both.

   ```csharp
   builder.Services.AddSubhuUI();
   ```

6. Use components in a page with an interactive render mode:

   ```razor
   @page "/customer"
   @rendermode InteractiveServer

   <EditForm Model="_customer" OnValidSubmit="Save">
       <DataAnnotationsValidator />
       <SubhuTextBox @bind-Value="_customer.Name" Label="Name" Required="true" />
       <SubhuButton Type="submit" Kind="SubhuButtonKind.Primary">Save</SubhuButton>
   </EditForm>
   ```

There is no script to add. The package has one small JavaScript module (keyboard handling, caret position, dialogs), which
components load when they need it. [Render modes](blazor-controls.md#render-modes) lists what works without interactivity.

## ASP.NET Core

For MVC views and Razor Pages.

1. Use a project that targets `net10.0` or later.
2. Add the package:

   ```powershell
   dotnet add package Subhu.UI.AspNetCore --prerelease
   ```

3. Add the tag helpers to `_ViewImports.cshtml`:

   ```cshtml
   @using Subhu.UI
   @addTagHelper *, Subhu.UI.AspNetCore
   ```

4. In the layout, add the style sheet to the `head`, and the toasts and the script to the end of the `body`:

   ```cshtml
   <link rel="stylesheet" href="~/_content/Subhu.UI.AspNetCore/subhu-ui.css" />
   ```

   ```cshtml
   <subhu-toast-host />
   <subhu-scripts />
   ```

5. Use the editors in a form:

   ```cshtml
   <form method="post">
       <subhu-text-box asp-for="Input.Name" />
       <subhu-button type="submit" kind="Primary">Save</subhu-button>
   </form>
   ```

See [ASP.NET Core tag helpers](aspnetcore-controls.md).

## Angular

1. Use Angular 22.3 or later.
2. Install the package from the folder:

   ```powershell
   npm install D:\path\to\Subhu\artifacts\packages\subhu-ui-angular-0.1.0-preview.1.tgz
   ```

3. Add the style sheet to `styles` in `angular.json`:

   ```json
   "styles": ["node_modules/@subhu/ui-angular/subhu-ui.css", "src/styles.css"]
   ```

4. Import the components that a component uses:

   ```ts
   @Component({
     selector: 'app-customer',
     imports: [SubhuTextBox],
     template: `<subhu-text-box [(value)]="name" label="Name" />`,
   })
   export class Customer {
     readonly name = signal('');
   }
   ```

See [Angular components](angular-controls.md).
