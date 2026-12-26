# Getting started

The packages are not on nuget.org yet. Build them and use the folder as a package source:

```powershell
./eng/validate.ps1
dotnet nuget add source D:\path\to\Subhu\artifacts\packages --name subhu-local
```

## Windows Forms

1. Use a project that targets `net10.0-windows` or later. .NET Framework is not supported.
2. Add the package:

   ```powershell
   dotnet add package Subhu.UI.WinForms --prerelease
   ```

3. Add controls to a form:

   ```csharp
   using Subhu.UI;
   using Subhu.UI.WinForms;

   var name = new SubhuTextBox { PlaceholderText = "Company name", Location = new Point(12, 36), Width = 240 };
   var save = new SubhuButton { Text = "&Save", Kind = SubhuButtonKind.Primary, Location = new Point(12, 80) };
   save.Click += (_, _) => SubhuToast.Show(this, $"Saved {name.Text}.", SubhuSeverity.Success);
   Controls.AddRange([new SubhuLabel { Text = "&Name", Location = new Point(12, 12) }, name, save]);
   ```

4. Turn on Per-Monitor V2 in the project file, so that controls are sharp on every screen:

   ```xml
   <ApplicationHighDpiMode>PerMonitorV2</ApplicationHighDpiMode>
   ```

**Designer.** The controls have standard designer attributes and use only built-in editors, so they need no designer
package. They have not been tested in the Visual Studio designer or Toolbox yet. Creating them in code is tested.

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
