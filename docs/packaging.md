# Packaging and publishing

## Layout

| Folder | Contents |
|---|---|
| `src/Subhu.UI.Core` | Code used by all .NET suites. No UI framework. |
| `src/Subhu.UI.WinForms`, `src/Subhu.UI.Blazor`, `src/Subhu.UI.AspNetCore` | The control suites for .NET. They do not reference each other. |
| `src/Subhu.UI.WinForms.Grid` | The data grid. It uses internal code of `Subhu.UI.WinForms`, so both must have the same version. |
| `src/Subhu.UI.Angular` | An npm workspace: the Angular suite in `projects/ui` and its gallery in `projects/gallery` |
| `eng/WinFormsChecks` | A program that checks the behavior of the Windows Forms controls |
| `eng/WebChecks` | A program that starts the Blazor and ASP.NET Core galleries, reads their pages and posts their forms |
| `eng/rule-cases.json` | Cases for the input rules. The C# code, the script and the Angular suite must all pass them. |
| `samples` | The galleries. They are not packed. |
| `eng/validate.ps1` | Builds, packs and checks. It publishes nothing. |

`subhu-ui.css` exists once, in `src/Subhu.UI.Blazor/wwwroot`. The builds of the ASP.NET Core and Angular suites copy it.

The package ID, assembly name and folder name are equal. The namespace is also equal, except that types of `Subhu.UI.Core` are
in `Subhu.UI`. The types of `Subhu.UI.WinForms.Grid` are in
`Subhu.UI.WinForms`. A large control gets its own package, so that an application with
only a text box does not carry a grid.

## Metadata

`src/Directory.Build.props` sets the authors, MIT license expression, icon, repository, symbol package (`.snupkg`) and Source
Link for all packages. Each project adds its description and tags, and each package has its own README.

## Versions

All packages have one version, set in `Directory.Build.props` and in the two `package.json` files of the Angular suite, and follow [Semantic Versioning](https://semver.org). Release
them together. Before 1.0, a minor version can break the API; after 1.0, only a major version can.

After the first stable release, set `PackageValidationBaselineVersion`, so that packing fails when a change breaks the API.

A target framework is added when the checks pass on it, and removed in a minor version (before 1.0) or major version (after
1.0) when Microsoft no longer supports it.

## Check locally

```powershell
./eng/validate.ps1
```

It builds in Release, checks the controls, builds and tests the Angular suite, compares the style sheet with the design tokens, packs into `artifacts/packages`, checks the contents and
dependencies of each package, and builds a Windows Forms app and a web app that use the new packages on both frameworks. The Angular gallery is built with the npm
package.

## Publish

Nothing is published now, and there is no publishing pipeline. Decide these first:

1. `[CONFIRM]` **The name.** Search the trademark registers of the countries where the packages will be used. The short check
   in [Research](research.md#the-name) is not enough. A package ID cannot be renamed or deleted after publishing.
2. `[CONFIRM]` **The nuget.org owner.** Use an organization, not a personal account. Then ask for
   [prefix reservation](https://learn.microsoft.com/en-us/nuget/nuget-org/id-prefix-reservation).

3. `[CONFIRM]` **The npm scope.** `@subhu` must belong to you on npmjs.com. If it is taken, rename the package first.

Then, for each release:

1. Set the version in `Directory.Build.props` and both `package.json` files, and commit it. Source Link needs a pushed commit.
2. Set the environment variable `CI` to `true`, so that the build does not contain local paths.
3. Run `./eng/validate.ps1` and open the packages in
   [NuGet Package Explorer](https://github.com/NuGetPackageExplorer/NuGetPackageExplorer).
4. Tag the commit, for example `v0.1.0-preview.1`.
5. The package owner pushes `artifacts/packages/*.nupkg` to nuget.org, Core first and the grid after `Subhu.UI.WinForms`. Prefer
   [trusted publishing](https://learn.microsoft.com/en-us/nuget/nuget-org/trusted-publishing) from GitHub Actions, which needs no
   stored API key. The owner of the npm scope publishes `artifacts/packages/*.tgz` in the same way. Never put a key in the repository.
