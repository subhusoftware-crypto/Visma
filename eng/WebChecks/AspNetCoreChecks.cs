using System.Net;
using System.Net.Http.Json;

namespace Subhu.UI.WebChecks;

internal static class AspNetCoreChecks
{
    public static async Task RunAsync(Site site)
    {
        var page = await site.GetAsync("/");

        await Check.Run("no tag helper stays in the page", () =>
            Check.That(!page.Html.Contains("<subhu-", StringComparison.Ordinal), "An element with the prefix subhu- was not processed."));

        await Check.Run("text box takes everything from the model", () =>
        {
            var name = page.ById("Input_Name");
            Check.Equal("Input.Name", name["name"], "name");
            Check.Equal("60", name["maxlength"], "maxlength");
            Check.Equal("Company name", name["placeholder"], "placeholder");
            Check.Equal("true", name["aria-required"], "aria-required");
            Check.Equal("Enter a name.", name["data-val-required"], "data-val-required");
            Check.Equal("Input_Name-description", name["aria-describedby"], "aria-describedby");
            Check.Equal("email", page.ById("Input_Email")["type"], "The type of the email editor");
        });

        await Check.Run("every ARIA reference and label has a target", () =>
        {
            var elements = page.Elements().ToList();
            var ids = elements.Select(item => item.Attributes.GetValueOrDefault("id")).OfType<string>().ToList();
            Check.Equal(ids.Count, ids.Distinct().Count(), "The number of different IDs");
            foreach (var (_, attributes) in elements)
            {
                foreach (var name in new[] { "aria-describedby", "aria-labelledby", "aria-controls", "for", "list" })
                {
                    foreach (var id in attributes.GetValueOrDefault(name, "").Split(' ', StringSplitOptions.RemoveEmptyEntries))
                    {
                        Check.That(ids.Contains(id), $"{name} refers to '{id}', which is not in the page.");
                    }
                }
            }
        });

        await Check.Run("numbers, dates and times are formatted", () =>
        {
            Check.Equal("1234.50", page.ById("Input_Amount")["value"], "The amount");
            Check.Equal("10000000", page.ById("Input_Amount")["aria-valuemax"], "The maximum from [Range]");
            Check.Equal("2026-01-15", page.ById("Input_Date")["value"], "The date");
            Check.Equal("09:30", page.ById("Input_Time")["value"], "The time");
        });

        await Check.RunAsync("a valid post is bound, redirected and reported by a toast once", async () =>
        {
            var saved = await site.PostAsync("/", page, ("Input.Name", "A & B <Ltd>"), ("Input.Phone", "(555) 123-4567"), ("Input.UnitId", "3"), ("Input.Urgent", "true"));
            var state = WebUtility.HtmlDecode(saved.Html);
            foreach (var part in new[] { "Name = A & B <Ltd>", "Amount = 1234.50", "Quantity = 1500", "UnitId = 3", "Branch = Kathmandu", "Taxable = True", "Urgent = True", "Payment = cash", "Time = 9:30 AM" })
            {
                Check.That(state.Contains(part, StringComparison.Ordinal), $"The saved entry does not contain '{part}'.");
            }

            Check.That(!saved.Html.Contains("<Ltd>", StringComparison.Ordinal), "The name is not encoded.");
            Check.That(saved.Html.Contains("The entry was saved.", StringComparison.Ordinal), "The toast is missing.");
            Check.That(!(await site.GetAsync("/")).Html.Contains("The entry was saved.", StringComparison.Ordinal), "The toast appears twice.");
        });

        await Check.RunAsync("an unchecked box posts false", async () =>
        {
            var saved = await site.PostAsync("/", page, ("Input.Name", "A"), ("Input.Taxable", "false"));
            Check.That(saved.Html.Contains("Taxable = False", StringComparison.Ordinal), "Taxable was not saved as false.");
        });

        await Check.RunAsync("a wrong post keeps what was typed and shows the errors", async () =>
        {
            var failed = await site.PostAsync("/", page, ("Input.Name", ""), ("Input.Amount", "abc"), ("Input.Quantity", "0"), ("Input.UnitId", ""), ("Input.Notes", "<b>\"x\"</b>"));
            Check.Equal("Enter a name.", failed.Errors("Input_Name"), "The error of the name");
            Check.Equal("Choose a unit.", failed.Errors("Input_UnitId"), "The error of the unit");
            Check.Equal("Enter a quantity from 1 to 100,000.", failed.Errors("Input_Quantity"), "The error of the quantity");
            Check.Equal("true", failed.ById("Input_Name")["aria-invalid"], "aria-invalid");
            Check.Equal("abc", failed.ById("Input_Amount")["value"], "The typed amount");
            Check.That(failed.Html.Contains("&lt;b&gt;", StringComparison.Ordinal) && !failed.Html.Contains("<b>", StringComparison.Ordinal), "The notes are not encoded.");
            Check.That(!failed.Fields().Any(field => field.Key == "Input.UnitId" && field.Value == "2"), "The old unit is selected again.");
        });

        await Check.RunAsync("numbers use the culture of the request, dates do not", async () =>
        {
            var german = await site.GetAsync("/?culture=de-DE");
            Check.Equal("1234,50", german.ById("Input_Amount")["value"], "The amount");
            Check.That(german.Html.Contains("\"decimal\":\",\"", StringComparison.Ordinal), "The script does not get the decimal separator.");
            var failed = await site.PostAsync("/?culture=de-DE", german, ("Input.Name", ""), ("Input.Amount", "99,25"), ("Input.Date", "2026-02-03"));
            Check.Equal("", failed.Errors("Input_Amount"), "The error of the amount");
            Check.Equal("", failed.Errors("Input_Date"), "The error of the date");
            Check.Equal("2026-02-03", failed.ById("Input_Date")["value"], "The date");
        });

        await Check.RunAsync("the MVC view works with enumerations, lists and passwords", async () =>
        {
            var view = await site.GetAsync("/Contact");
            Check.Equal("name", view.ById("Name")["data-test"], "An extra attribute");
            Check.Equal("vui-input wide", view.ById("Name")["class"], "The classes");
            Check.That(view.ById("Name").ContainsKey("autofocus"), "autofocus is missing.");
            Check.That(view.ById("Offices").ContainsKey("multiple"), "The list does not allow several choices.");
            var sent = await site.PostAsync("/Contact", view, ("Name", "Asha"), ("Pin", "secret-pin"));
            Check.That(sent.Html.Contains("Received Asha, Support, Bergen&#x2B;Pokhara", StringComparison.Ordinal), "The posted values are wrong.");
            Check.That(!sent.Html.Contains("secret-pin", StringComparison.Ordinal), "The password was sent back.");
        });

        await Check.RunAsync("the theme and the static files are served", async () =>
        {
            Check.That((await site.GetAsync("/?dark=true&compact=true")).Html.Contains("color-scheme:dark;--vui-background:#10181B", StringComparison.Ordinal), "The dark palette is missing.");
            foreach (var file in new[] { "subhu-ui.css", "subhu-ui.js", "subhu-rules.js" })
            {
                using var response = await site.Client.GetAsync("/_content/Subhu.UI.AspNetCore/" + file);
                Check.Equal(HttpStatusCode.OK, response.StatusCode, file);
            }

            var cities = await site.Client.GetFromJsonAsync<string[]>("/api/cities?q=bi");
            Check.Equal("Biratnagar,Birgunj", string.Join(',', cities!), "The suggestions");
        });
    }
}
