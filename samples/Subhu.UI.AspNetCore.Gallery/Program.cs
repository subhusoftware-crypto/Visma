using Subhu.UI;
using Subhu.UI.AspNetCore.Gallery;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorPages();
builder.Services.AddControllersWithViews();

var app = builder.Build();
app.UseRequestLocalization("en-US", "en-IN", "de-DE");
app.MapStaticAssets();
app.MapRazorPages().WithStaticAssets();
app.MapDefaultControllerRoute().WithStaticAssets();
app.MapGet("/api/cities", (string? q) => SampleData.Cities.Where(city => SubhuFilter.IsMatch(city, q, SubhuFilterMode.Contains)));
app.Run();
