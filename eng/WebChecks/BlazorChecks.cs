namespace Subhu.UI.WebChecks;

/// <summary>Checks the parts of the Blazor suite that work without a browser: prerendering and static forms.</summary>
internal static class BlazorChecks
{
    public static async Task RunAsync(Site site)
    {
        foreach (var path in new[] { "/", "/wasm", "/auto" })
        {
            await Check.RunAsync($"the gallery is prerendered at {path}", async () =>
            {
                var page = await site.GetAsync(path);
                Check.Equal("1,234.50", page.ById("amount")["value"], "The amount");
                Check.Equal("combobox", page.ById("unit")["role"], "The role of the combo box");
                Check.Equal("Box", page.ById("unit")["value"], "The unit");
                Check.Equal("2026-01-15", page.ById("date")["value"], "The date");
            });
        }

        await Check.RunAsync("a static form is posted", async () =>
        {
            var form = await site.GetAsync("/static");
            var sent = await site.PostAsync("/static", form, ("Input.Name", "Asha"), ("Input.Quantity", "4"), ("Input.Date", "2026-03-04"), ("Input.Accepted", "true"));
            Check.That(sent.Html.Contains("Received Asha, 4, 2026-03-04, True", StringComparison.Ordinal), "The posted values are wrong.");
        });

        await Check.RunAsync("a static form shows its errors", async () =>
        {
            var form = await site.GetAsync("/static");
            var sent = await site.PostAsync("/static", form, ("Input.Name", ""), ("Input.Quantity", "11"));
            Check.That(sent.Html.Contains("Enter a name.", StringComparison.Ordinal), "The error of the name is missing.");
            Check.That(sent.Html.Contains("Enter a quantity from 1 to 10.", StringComparison.Ordinal), "The error of the quantity is missing.");
        });

        await Check.RunAsync("the static files are served", async () =>
        {
            foreach (var file in new[] { "subhu-ui.css", "subhu-ui.js" })
            {
                using var response = await site.Client.GetAsync("/_content/Subhu.UI.Blazor/" + file);
                Check.That(response.IsSuccessStatusCode, $"{file} answered {(int)response.StatusCode}.");
            }
        });
    }
}
