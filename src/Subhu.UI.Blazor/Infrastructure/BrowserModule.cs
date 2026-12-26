using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Subhu.UI.Blazor.Infrastructure;

/// <summary>
/// Calls the package's JavaScript module. The module loads on first use, so pages without a component that needs it
/// never request it. Use it only after rendering: there is no browser during prerendering.
/// </summary>
internal sealed class BrowserModule(IJSRuntime runtime) : IAsyncDisposable
{
    private const string Path = "./_content/Subhu.UI.Blazor/subhu-ui.js";

    private Task<IJSObjectReference>? _module;

    public async ValueTask InvokeAsync(string function, params object?[] args)
    {
        try
        {
            _module ??= runtime.InvokeAsync<IJSObjectReference>("import", Path).AsTask();
            var module = await _module;
            await module.InvokeVoidAsync(function, args);
        }
        catch (JSDisconnectedException)
        {
            // The user closed the page while the call was on its way.
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_module is null)
        {
            return;
        }

        try
        {
            var module = await _module;
            await module.DisposeAsync();
        }
        catch (Exception exception) when (exception is JSDisconnectedException or JSException or OperationCanceledException)
        {
            // Nothing is left to release when the page is gone or the module never loaded.
        }
    }
}
