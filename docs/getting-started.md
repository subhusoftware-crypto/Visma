# Getting started

## Windows Forms

You need DevExpress WinForms 26.2.3 from its installer, with a registered license, and a project for .NET 10 or later on
Windows. .NET Framework is not supported.

1. Add a project reference to `src/Subhu.UI.WinForms/Subhu.UI.WinForms.csproj`. It is not a package: see
   [Packaging](packaging.md#windows-forms).
2. Import the DevExpress references and turn on Per-Monitor V2 in the project file of the application:

   ```xml
   <Import Project="path/to/eng/DevExpress.props" />
   <PropertyGroup>
     <ApplicationHighDpiMode>PerMonitorV2</ApplicationHighDpiMode>
   </PropertyGroup>
   ```

   Leave out the import when the application already has its own references to the same DevExpress version. When DevExpress is
   in another folder, set the environment variable `DevExpressInstallRoot`.
3. Set up the framework once, before the first form:

   ```csharp
   using Subhu.UI;
   using Subhu.UI.WinForms;

   ApplicationConfiguration.Initialize();
   SubhuUI.Initialize(options =>
   {
       options.Theme = SubhuTheme.Standard;
       options.Density = SubhuDensity.Compact;
       options.FontFamily = "Bookman Old Style";
   });
   Application.Run(new MainForm());
   ```

4. Derive forms from `DevExpress.XtraEditors.XtraForm`, so that the skin also paints the form, and add
   [controls](winforms-controls.md).

**Designer.** The designer does not run `Initialize`, so it shows the controls with the DevExpress defaults. No control needs a
database, a login or a configuration file. `eng/WinFormsChecks` checks the code that a designer writes. The controls have not
been tried in Visual Studio itself yet.

## Blazor

The packages are not on nuget.org yet. Build them and use the folder as a package source:

```powershell
./eng/validate.ps1
dotnet nuget add source D:\path\to\Subhu\artifacts\packages --name subhu-local
```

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
