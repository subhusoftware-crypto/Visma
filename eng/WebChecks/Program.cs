using System.Diagnostics;
using Subhu.UI.WebChecks;

// Checks the web suites from the outside: it starts the galleries and reads and posts their pages. Build the solution first.
// Usage: WebChecks [folder with the build output of dotnet build --artifacts-path]
var framework = $"net{Environment.Version.Major}.0";
var configuration = AppContext.BaseDirectory.Contains("release", StringComparison.OrdinalIgnoreCase) ? "Release" : "Debug";
var root = new DirectoryInfo(Environment.CurrentDirectory);
while (!File.Exists(Path.Combine(root.FullName, "Subhu.UI.slnx")))
{
    root = root.Parent ?? throw new InvalidOperationException("Run the checks inside the repository.");
}

var time = Stopwatch.StartNew();
await RuleChecks.RunAsync();

// Both galleries start at the same time, because starting is the slow part.
var aspNetCore = StartAsync("Subhu.UI.AspNetCore.Gallery");
var blazor = StartAsync("Subhu.UI.Blazor.Gallery");
await using (var site = await aspNetCore)
{
    await AspNetCoreChecks.RunAsync(site);
}

await using (var site = await blazor)
{
    await BlazorChecks.RunAsync(site);
}

Console.WriteLine($"{framework}: {Check.Passed} passed, {Check.Failed} failed, {time.Elapsed.TotalSeconds:0.0} s");
return Check.Failed == 0 ? 0 : 1;

Task<Site> StartAsync(string name)
{
    var project = Path.Combine(root.FullName, "samples", name);
    var output = args.Length > 0
        ? Path.Combine(args[0], "bin", name, $"{configuration}_{framework}".ToLowerInvariant())
        : Path.Combine(project, "bin", configuration, framework);
    return Site.StartAsync(Path.Combine(output, name + ".dll"), project);
}
