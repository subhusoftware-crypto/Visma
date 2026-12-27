#Requires -Version 7.4
<#
.SYNOPSIS
    Builds, packs and checks the Subhu UI packages. It publishes nothing.
.DESCRIPTION
    1. Builds the solution in Release. Warnings are errors.
    2. Checks the behavior of the Windows Forms controls on both frameworks. Forms open outside the screen.
    3. Checks that the defaults in subhu-ui.css equal the values in Subhu.UI.Core.
    4. Packs the packages into artifacts/packages. The SDK also validates the public API across frameworks.
    5. Checks what is inside each package.
    6. Builds a Windows Forms app and a Blazor app that use the packages from artifacts/packages.
    The script deletes and recreates artifacts/packages and artifacts/consumer. Run it on Windows.
#>
[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true

$root = Split-Path $PSScriptRoot
$packages = Join-Path $root 'artifacts/packages'
$consumer = Join-Path $root 'artifacts/consumer'
$ids = 'Subhu.UI.Core', 'Subhu.UI.WinForms', 'Subhu.UI.WinForms.Grid', 'Subhu.UI.Blazor'

function Write-Step([string] $Text) { Write-Host "`n== $Text" -ForegroundColor Cyan }

function Assert-That([bool] $Condition, [string] $Message) {
    if (-not $Condition) { throw $Message }
}

Remove-Item $packages, $consumer -Recurse -Force -ErrorAction Ignore

Write-Step 'Build'
dotnet build (Join-Path $root 'Subhu.UI.slnx') -c Release -v quiet --nologo

Write-Step 'Check the Windows Forms controls'
$results = 'net10.0-windows', 'net11.0-windows' | ForEach-Object -Parallel {
    $PSNativeCommandUseErrorActionPreference = $false
    $lines = & (Join-Path $using:root "eng/WinFormsChecks/bin/Release/$_/WinFormsChecks.exe") 2>&1
    [pscustomobject]@{ Framework = $_; ExitCode = $LASTEXITCODE; Text = $lines -join "`n" }
}
foreach ($result in $results) { Write-Host "$($result.Framework)`n$($result.Text)" }
Assert-That (@($results | Where-Object ExitCode -EQ 0).Count -eq 2) 'A check of the Windows Forms controls failed.'

Write-Step 'Compare the style sheet with the design tokens'
# A child process loads the assembly, so that this session does not lock it.
$tokens = pwsh -NoProfile -Command {
    param($Path)
    Add-Type -Path $Path
    [Subhu.UI.SubhuPalette]::Light.ToCssVariables() + [Subhu.UI.SubhuMetrics]::For('Comfortable').ToCssVariables()
} -args (Join-Path $root 'src/Subhu.UI.Core/bin/Release/net10.0/Subhu.UI.Core.dll')
$css = Get-Content (Join-Path $root 'src/Subhu.UI.Blazor/wwwroot/subhu-ui.css') -Raw
$defaults = [regex]::Match($css, '(?s):root\s*\{(.*?)\}').Groups[1].Value
$pattern = '(--vui-[\w-]+|color-scheme)\s*:\s*([^;]+);'
$expected = @([regex]::Matches($tokens, $pattern) | ForEach-Object { "$($_.Groups[1]): $($_.Groups[2])".Trim() } | Sort-Object)
$actual = @([regex]::Matches($defaults, $pattern) | ForEach-Object { "$($_.Groups[1]): $($_.Groups[2])".Trim() } | Sort-Object)
Assert-That ($expected.Count -gt 10) 'No design tokens were read.'
$difference = Compare-Object $expected $actual
Assert-That (-not $difference) "subhu-ui.css differs from Subhu.UI.Core (<= Core, => CSS):`n$($difference | Out-String)"
Write-Host "$($expected.Count) values are equal."

Write-Step 'Pack'
foreach ($id in $ids) {
    dotnet pack (Join-Path $root "src/$id/$id.csproj") -c Release --no-build -v quiet --nologo
}

Write-Step 'Check the package contents'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$version = $null
foreach ($id in $ids) {
    $file = @(Get-ChildItem $packages -Filter "$id.*.nupkg" | Where-Object Name -Match "^$([regex]::Escape($id))\.\d")
    Assert-That ($file.Count -eq 1) "Expected one package for $id."
    $version = $file[0].BaseName.Substring($id.Length + 1)
    Assert-That (Test-Path (Join-Path $packages "$id.$version.snupkg")) "The symbol package of $id is missing."

    $zip = [IO.Compression.ZipFile]::OpenRead($file[0].FullName)
    try {
        $entries = @($zip.Entries.FullName)
        $reader = [IO.StreamReader]::new($zip.GetEntry("$id.nuspec").Open())
        [xml] $nuspec = $reader.ReadToEnd()
        $reader.Dispose()
    }
    finally {
        $zip.Dispose()
    }

    $suffix = $id -like 'Subhu.UI.WinForms*' ? '-windows7.0' : ''
    $required = @('README.md', 'icon.png')
    foreach ($framework in 'net10.0', 'net11.0') {
        $required += "lib/$framework$suffix/$id.dll", "lib/$framework$suffix/$id.xml"
    }
    if ($id -eq 'Subhu.UI.Blazor') { $required += 'staticwebassets/subhu-ui.css', 'staticwebassets/subhu-ui.js' }
    foreach ($entry in $required) { Assert-That ($entry -in $entries) "$id does not contain $entry." }

    $metadata = $nuspec.package.metadata
    Assert-That ($metadata.license.InnerText -eq 'MIT') "$id has no MIT license expression."
    $dependencies = @($metadata.SelectNodes("//*[local-name()='dependency']") | ForEach-Object { $_.id } | Sort-Object -Unique)
    $allowed = @('Subhu.UI.Core', 'Microsoft.AspNetCore.Components.Web')
    if ($id -eq 'Subhu.UI.WinForms.Grid') { $allowed = @('Subhu.UI.WinForms') }
    foreach ($dependency in $dependencies) { Assert-That ($dependency -in $allowed) "$id depends on $dependency." }
    Write-Host "$id $version depends on: $($dependencies.Count ? ($dependencies -join ', ') : 'nothing')"
}

Write-Step 'Use the packages in new projects'
$null = New-Item $consumer -ItemType Directory -Force
# Empty files stop the settings of this repository from reaching the consumer projects. The separate package folder
# makes sure that the packages just built are used, not older ones with the same version.
'<Project />' | Set-Content (Join-Path $consumer 'Directory.Build.props')
@"
<configuration>
  <config><add key="globalPackagesFolder" value="packages-cache" /></config>
  <packageSources><clear /><add key="local" value="../packages" /><add key="nuget.org" value="https://api.nuget.org/v3/index.json" /></packageSources>
  <packageSourceMapping><clear />
    <packageSource key="local"><package pattern="Subhu.UI.*" /></packageSource>
    <packageSource key="nuget.org"><package pattern="*" /></packageSource>
  </packageSourceMapping>
</configuration>
"@ | Set-Content (Join-Path $consumer 'nuget.config')

$forms = New-Item (Join-Path $consumer 'FormsApp') -ItemType Directory
@"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><OutputType>WinExe</OutputType><TargetFrameworks>net10.0-windows;net11.0-windows</TargetFrameworks>
    <UseWindowsForms>true</UseWindowsForms><Nullable>enable</Nullable><ImplicitUsings>enable</ImplicitUsings><TreatWarningsAsErrors>true</TreatWarningsAsErrors></PropertyGroup>
  <ItemGroup><PackageReference Include="Subhu.UI.WinForms.Grid" Version="$version" /></ItemGroup>
</Project>
"@ | Set-Content (Join-Path $forms 'FormsApp.csproj')
@'
using Subhu.UI;
using Subhu.UI.WinForms;

SubhuUI.Initialize(options => options.Palette = SubhuPalette.Dark);
using var form = new Form();
form.Controls.Add(new SubhuNumericBox { DecimalPlaces = 2, Value = 1.5m });
var grid = new SubhuDataGrid();
grid.Columns.Add(new SubhuGridTextColumn("Name", "Length"));
grid.DataSource = new List<string> { "one" };
form.Controls.Add(grid);
return form.Controls.Count - 2 + grid.RowCount - 1;
'@ | Set-Content (Join-Path $forms 'Program.cs')

$web = New-Item (Join-Path $consumer 'WebApp') -ItemType Directory
@"
<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup><TargetFrameworks>net10.0;net11.0</TargetFrameworks><Nullable>enable</Nullable><ImplicitUsings>enable</ImplicitUsings><TreatWarningsAsErrors>true</TreatWarningsAsErrors></PropertyGroup>
  <ItemGroup><PackageReference Include="Subhu.UI.Blazor" Version="$version" /></ItemGroup>
</Project>
"@ | Set-Content (Join-Path $web 'WebApp.csproj')
@'
using Subhu.UI.Blazor;
using WebApp;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddSubhuUI();
var app = builder.Build();
app.UseAntiforgery();
app.MapStaticAssets();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
app.Run();
'@ | Set-Content (Join-Path $web 'Program.cs')
@'
@using Subhu.UI
@using Subhu.UI.Blazor
@page "/"
<SubhuThemeProvider Palette="SubhuPalette.Dark"><SubhuTextBox @bind-Value="_name" Label="Name" /></SubhuThemeProvider>
@code { private string? _name; }
'@ | Set-Content (Join-Path $web 'App.razor')

foreach ($framework in 'net10.0-windows', 'net11.0-windows') {
    dotnet run --project $forms -f $framework -v quiet
    Write-Host "FormsApp ran on $framework."
}
foreach ($framework in 'net10.0', 'net11.0') {
    $output = Join-Path $consumer "publish/$framework"
    dotnet publish $web -f $framework -o $output -v quiet --nologo
    foreach ($asset in 'subhu-ui.css', 'subhu-ui.js') {
        Assert-That (Test-Path (Join-Path $output "wwwroot/_content/Subhu.UI.Blazor/$asset")) "$asset was not published for $framework."
    }
    Write-Host "WebApp was published for $framework with its assets."
}

Write-Step "All checks passed. The packages are in $packages"
