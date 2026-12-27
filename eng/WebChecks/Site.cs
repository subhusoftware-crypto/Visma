using System.Diagnostics;

namespace Subhu.UI.WebChecks;

/// <summary>A gallery that runs in its own process on a free port of this computer.</summary>
internal sealed class Site : IAsyncDisposable
{
    private readonly Process _process;

    private Site(Process process, Uri address)
    {
        _process = process;
        Client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = true }) { BaseAddress = address };
    }

    public HttpClient Client { get; }

    public static async Task<Site> StartAsync(string assembly, string projectFolder)
    {
        Check.That(File.Exists(assembly), $"Build the solution first: {assembly} is missing.");
        var start = new ProcessStartInfo("dotnet") { WorkingDirectory = projectFolder, RedirectStandardOutput = true, UseShellExecute = false };
        start.ArgumentList.Add(assembly);
        start.ArgumentList.Add("--urls");
        start.ArgumentList.Add("http://127.0.0.1:0");
        start.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";
        var process = Process.Start(start)!;
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        const string marker = "Now listening on: ";
        while (await process.StandardOutput.ReadLineAsync(limit.Token) is { } line)
        {
            if (line.IndexOf(marker, StringComparison.Ordinal) is var index and >= 0)
            {
                // Read on, because a full pipe would stop the site.
                _ = process.StandardOutput.ReadToEndAsync(CancellationToken.None);
                return new Site(process, new Uri(line[(index + marker.Length)..].Trim()));
            }
        }

        throw new InvalidOperationException($"{Path.GetFileName(assembly)} stopped before it was ready.");
    }

    public async Task<Page> GetAsync(string path) => new(await Client.GetStringAsync(path));

    /// <summary>Posts a form as a browser does: the fields of the page with some changes.</summary>
    public async Task<Page> PostAsync(string path, Page page, params (string Name, string? Value)[] changes)
    {
        var fields = page.Fields();
        foreach (var group in changes.GroupBy(change => change.Name))
        {
            fields.RemoveAll(field => field.Key == group.Key);
            fields.AddRange(group.Where(change => change.Value is not null).Select(change => new KeyValuePair<string, string>(change.Name, change.Value!)));
        }

        using var content = new FormUrlEncodedContent(fields);
        using var response = await Client.PostAsync(path, content);
        var html = await response.Content.ReadAsStringAsync();
        Check.That(response.IsSuccessStatusCode, $"POST {path} answered {(int)response.StatusCode}.");
        return new Page(html);
    }

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        _process.Kill(entireProcessTree: true);
        await _process.WaitForExitAsync();
        _process.Dispose();
    }
}
