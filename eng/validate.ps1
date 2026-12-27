#Requires -Version 7.4
<#
.SYNOPSIS
    Builds, packs and checks the Subhu UI packages. It publishes nothing.
.DESCRIPTION
    1. Builds the solution in Release. Warnings are errors.
    2. Checks the behavior of the controls on both frameworks. Forms open outside the screen, and the web galleries run on
       a free local port.
    3. Installs the npm packages of the Angular suite, then builds and tests it.
    4. Checks that the defaults in subhu-ui.css equal the values in Subhu.UI.Core.
    5. Packs the packages into artifacts/packages. The SDK also validates the public API across frameworks.
    6. Checks what is inside each package.
    7. Builds a Windows Forms app and a web app that use the packages from artifacts/packages.
    The script deletes and recreates artifacts/packages and artifacts/consumer. Run it on Windows.
.PARAMETER SkipAngular
    Leaves out the Angular suite and the script tests, which need Node.js.
#>
[CmdletBinding()]
param([switch] $SkipAngular)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true

$root = Split-Path $PSScriptRoot
$packages = Join-Path $root 'artifacts/packages'
$consumer = Join-Path $root 'artifacts/consumer'
$ids = 'Subhu.UI.Core', 'Subhu.UI.WinForms', 'Subhu.UI.WinForms.Grid', 'Subhu.UI.Blazor', 'Subhu.UI.AspNetCore'
$angular = Join-Path $root 'src/Subhu.UI.Angular'

function Write-Step([string] $Text) { Write-Host "`n== $Text" -ForegroundColor Cyan }

function Assert-That([bool] $Condition, [string] $Message) {
    if (-not $Condition) { throw $Message }
}

Remove-Item $packages, $consumer -Recurse -Force -ErrorAction Ignore

Write-Step 'Build'
dotnet build (Join-Path $root 'Subhu.UI.slnx') -c Release -v quiet --nologo

Write-Step 'Check the controls'
$checks = 'WinFormsChecks/bin/Release/net10.0-windows/WinFormsChecks', 'WinFormsChecks/bin/Release/net11.0-windows/WinFormsChecks',
    'WebChecks/bin/Release/net10.0/WebChecks', 'WebChecks/bin/Release/net11.0/WebChecks'
$results = $checks | ForEach-Object -Parallel {
    $PSNativeCommandUseErrorActionPreference = $false
    Set-Location $using:root
    $lines = & (Join-Path $using:root "eng/$_.exe") 2>&1
    [pscustomobject]@{ Check = $_; ExitCode = $LASTEXITCODE; Text = $lines -join "`n" }
}
foreach ($result in $results) { Write-Host "$($result.Check)`n$($result.Text)" }
Assert-That (@($results | Where-Object ExitCode -EQ 0).Count -eq $checks.Count) 'A check of the controls failed.'

if (-not $SkipAngular) {
    Write-Step 'Check the scripts and the Angular suite'
    node --test --test-reporter=dot (Join-Path $root 'eng/rules.test.mjs')
    npm.cmd ci --prefix $angular --no-audit --no-fund
    npm.cmd run build --prefix $angular
    npm.cmd test --prefix $angular
}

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

if (-not $SkipAngular) {
    npm.cmd pack (Join-Path $angular 'dist/ui') --pack-destination $packages --silent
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
    if ($id -eq 'Subhu.UI.AspNetCore') {
        $required += 'staticwebassets/subhu-ui.css', 'staticwebassets/subhu-ui.js', 'staticwebassets/subhu-rules.js'
    }
    foreach ($entry in $required) { Assert-That ($entry -in $entries) "$id does not contain $entry." }

    $metadata = $nuspec.package.metadata
    Assert-That ($metadata.license.InnerText -eq 'MIT') "$id has no MIT license expression."
    $dependencies = @($metadata.SelectNodes("//*[local-name()='dependency']") | ForEach-Object { $_.id } | Sort-Object -Unique)
    $allowed = @('Subhu.UI.Core', 'Microsoft.AspNetCore.Components.Web')
    if ($id -eq 'Subhu.UI.WinForms.Grid') { $allowed = @('Subhu.UI.WinForms') }
    foreach ($dependency in $dependencies) { Assert-That ($dependency -in $allowed) "$id depends on $dependency." }
    Write-Host "$id $version depends on: $($dependencies.Count ? ($dependencies -join ', ') : 'nothing')"
}
if (-not $SkipAngular) {
    $archive = @(Get-ChildItem $packages -Filter 'subhu-ui-angular-*.tgz')
    Assert-That ($archive.Count -eq 1) 'Expected one npm package.'
    Assert-That ($archive[0].Name -eq "subhu-ui-angular-$version.tgz") "The npm package does not have version $version."
    # The tar of Windows, because another one in the path can read D: as the name of a computer.
    $entries = @(& "$env:SystemRoot/System32/tar.exe" -tf $archive[0].FullName)
    foreach ($entry in 'README.md', 'subhu-ui.css', 'fesm2022/subhu-ui-angular.mjs', 'types/subhu-ui-angular.d.ts') {
        Assert-That ("package/$entry" -in $entries) "The npm package does not contain $entry."
    }
    $manifest = Get-Content (Join-Path $angular 'dist/ui/package.json') -Raw | ConvertFrom-Json
    Assert-That (-not $manifest.PSObject.Properties['dependencies']) 'The npm package has dependencies.'
    Write-Host "$($archive[0].Name) needs: $($manifest.peerDependencies.PSObject.Properties.Name -join ', ')"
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
  <ItemGroup><PackageReference Include="Subhu.UI.Blazor" Version="$version" />
    <PackageReference Include="Subhu.UI.AspNetCore" Version="$version" /></ItemGroup>
</Project>
"@ | Set-Content (Join-Path $web 'WebApp.csproj')
@'
using Subhu.UI.Blazor;
using WebApp;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddSubhuUI();
builder.Services.AddRazorPages();
var app = builder.Build();
app.UseAntiforgery();
app.MapStaticAssets();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
app.MapRazorPages();
app.Run();
'@ | Set-Content (Join-Path $web 'Program.cs')
@'
@using Subhu.UI
@using Subhu.UI.Blazor
@page "/"
<SubhuThemeProvider Palette="SubhuPalette.Dark"><SubhuTextBox @bind-Value="_name" Label="Name" /></SubhuThemeProvider>
@code { private string? _name; }
'@ | Set-Content (Join-Path $web 'App.razor')
$null = New-Item (Join-Path $web 'Pages') -ItemType Directory
@'
@page "/form"
@addTagHelper *, Subhu.UI.AspNetCore
<subhu-numeric-box name="amount" label="Amount" value="1.5m" decimal-places="2" />
<subhu-scripts />
'@ | Set-Content (Join-Path $web 'Pages/Form.cshtml')

foreach ($framework in 'net10.0-windows', 'net11.0-windows') {
    dotnet run --project $forms -f $framework -v quiet
    Write-Host "FormsApp ran on $framework."
}
foreach ($framework in 'net10.0', 'net11.0') {
    $output = Join-Path $consumer "publish/$framework"
    dotnet publish $web -f $framework -o $output -v quiet --nologo
    foreach ($asset in 'Blazor/subhu-ui.css', 'Blazor/subhu-ui.js', 'AspNetCore/subhu-ui.css', 'AspNetCore/subhu-ui.js', 'AspNetCore/subhu-rules.js') {
        Assert-That (Test-Path (Join-Path $output "wwwroot/_content/Subhu.UI.$asset")) "$asset was not published for $framework."
    }
    Write-Host "WebApp was published for $framework with its assets."
}

Write-Step "All checks passed. The packages are in $packages"
