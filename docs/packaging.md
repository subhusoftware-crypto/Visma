# Packaging and publishing

## Layout

| Folder | Contents |
|---|---|
| `src/Subhu.UI.Core` | Code used by both platforms. No UI framework. |
| `src/Subhu.UI.Blazor` | The Blazor suite |
| `src/Subhu.UI.WinForms` | The Windows Forms framework. It is not packed. |
| `eng/DevExpress.props` | The DevExpress version, folder and references |
| `eng/WinFormsChecks` | A program that checks the Windows Forms controls |
| `samples` | The galleries. They are not packed. |
| `eng/validate.ps1` | Builds, packs and checks. It publishes nothing. |

The package ID, assembly name and folder name are equal. The namespace is also equal, except that types of `Subhu.UI.Core` are
in `Subhu.UI`, and the Windows Forms controls are in `Subhu.UI.WinForms.Controls`.

## Windows Forms

`Subhu.UI.WinForms` references the assemblies of the DevExpress installer. A package cannot name them as a dependency and must not
contain them, so applications use a project reference. A private package is possible later, if it depends on the DevExpress
packages of a licensed feed.

- To change the DevExpress version, edit only `eng/DevExpress.props`. The build stops when another version is installed. An
  application must use the same version.
- The DevExpress license is checked when you build. The key is in the user profile and never in this repository.
- An application is delivered with the DevExpress assemblies in its output folder. Which files may be redistributed is in the
  DevExpress license agreement.

## Metadata

`src/Directory.Build.props` sets the authors, MIT license expression, icon, repository, symbol package (`.snupkg`) and Source
Link for all packages. Each project adds its description and tags, and each package has its own README.

## Versions

All packages have one version, set in `Directory.Build.props`, and follow [Semantic Versioning](https://semver.org). Release
them together. Before 1.0, a minor version can break the API; after 1.0, only a major version can.

After the first stable release, set `PackageValidationBaselineVersion`, so that packing fails when a change breaks the API.

A target framework is added when the checks pass on it, and removed in a minor version (before 1.0) or major version (after
1.0) when Microsoft no longer supports it.

## Check locally

```powershell
./eng/validate.ps1
```

It builds in Release, checks the Windows Forms controls, compares the style sheet with the design tokens, packs into
`artifacts/packages`, checks the contents and dependencies of each package, and builds a Blazor app that uses the new packages on
both frameworks. It needs DevExpress.

## Publish

Nothing is published now, and there is no publishing pipeline. Decide these first:

1. `[CONFIRM]` **The name.** Search the trademark registers of the countries where the packages will be used. The short check
   in [Research](research.md#the-name) is not enough. A package ID cannot be renamed or deleted after publishing.
2. `[CONFIRM]` **The nuget.org owner.** Use an organization, not a personal account. Then ask for
   [prefix reservation](https://learn.microsoft.com/en-us/nuget/nuget-org/id-prefix-reservation).

Then, for each release:

1. Set the version in `Directory.Build.props` and commit it. Source Link needs a pushed commit.
2. Set the environment variable `CI` to `true`, so that the build does not contain local paths.
3. Run `./eng/validate.ps1` and open the packages in
   [NuGet Package Explorer](https://github.com/NuGetPackageExplorer/NuGetPackageExplorer).
4. Tag the commit, for example `v0.1.0-preview.1`.
5. The package owner pushes `artifacts/packages/*.nupkg` to nuget.org, Core first. Prefer
   [trusted publishing](https://learn.microsoft.com/en-us/nuget/nuget-org/trusted-publishing) from GitHub Actions, which needs no
   stored API key. Never put a key in the repository.
