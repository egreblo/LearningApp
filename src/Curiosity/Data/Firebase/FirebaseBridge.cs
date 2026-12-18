using Microsoft.JSInterop;

namespace Curiosity.Data.Firebase;

/// <summary>
/// Tanki omot oko <c>js/firebase-bridge.js</c>. Modul se učitava i inicijalizira pri prvom pozivu.
/// Jedina klasa koja zna za JS interop; ostatak Firebase koda poziva samo nju.
/// </summary>
public sealed class FirebaseBridge(IJSRuntime js, FirebaseConfig config) : IAsyncDisposable
{
    private Task<IJSObjectReference>? _module;

    private Task<IJSObjectReference> Module => _module ??= LoadAsync();

    private async Task<IJSObjectReference> LoadAsync()
    {
        var module = await js.InvokeAsync<IJSObjectReference>("import", "./js/firebase-bridge.js");
        await module.InvokeVoidAsync("init", config);
        return module;
    }

    public async Task<T> InvokeAsync<T>(string function, params object?[] args) =>
        await (await Module).InvokeAsync<T>(function, args);

    public async Task InvokeVoidAsync(string function, params object?[] args) =>
        await (await Module).InvokeVoidAsync(function, args);

    public async ValueTask DisposeAsync()
    {
        if (_module is { IsCompletedSuccessfully: true })
            await (await _module).DisposeAsync();
    }
}
