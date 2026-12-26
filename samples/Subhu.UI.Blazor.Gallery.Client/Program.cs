using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Subhu.UI.Blazor;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.Services.AddSubhuUI();
await builder.Build().RunAsync();
