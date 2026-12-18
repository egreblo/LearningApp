using Curiosity.Domain;
using Microsoft.JSInterop;

namespace Curiosity.Data.Firebase;

/// <summary>Prijava preko Firebase Auth (Google, skočni prozor). Stanje se čuva u pregledniku.</summary>
public sealed class FirebaseAuthService(FirebaseBridge bridge) : IAuthService, IDisposable
{
    /// <summary>Koliko dugo čekamo prvo stanje prijave prije nego što pretpostavimo "odjavljen".</summary>
    private static readonly TimeSpan InitTimeout = TimeSpan.FromSeconds(10);

    private readonly TaskCompletionSource _firstState = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private DotNetObjectReference<FirebaseAuthService>? _self;
    private Task? _init;

    public UserProfile? CurrentUser { get; private set; }

    public event Action? Changed;

    public Task InitializeAsync() => _init ??= InitializeCoreAsync();

    private async Task InitializeCoreAsync()
    {
        try
        {
            _self = DotNetObjectReference.Create(this);
            await bridge.InvokeVoidAsync("onAuthChanged", _self);
            await _firstState.Task.WaitAsync(InitTimeout);
        }
        catch (Exception)
        {
            // Neispravna konfiguracija ili nema mreže: tretiramo kao odjavljenog,
            // a pokušaj prijave će pokazati stvarnu grešku.
            _firstState.TrySetResult();
        }
    }

    [JSInvokable]
    public void OnAuthChanged(AuthUser? user)
    {
        CurrentUser = user is null ? null : new UserProfile(DisplayName(user), user.Email ?? "");
        _firstState.TrySetResult();
        Changed?.Invoke();
    }

    public async Task SignInWithGoogleAsync()
    {
        await InitializeAsync();
        await bridge.InvokeVoidAsync("signIn");
    }

    public async Task SignOutAsync() => await bridge.InvokeVoidAsync("signOutUser");

    public void Dispose() => _self?.Dispose();

    private static string DisplayName(AuthUser user)
    {
        if (!string.IsNullOrWhiteSpace(user.Name)) return user.Name.Trim();
        var email = user.Email ?? "";
        var at = email.IndexOf('@');
        return at > 0 ? email[..at] : "Korisnik";
    }

    /// <summary>Oblik korisnika koji vraća JS most.</summary>
    public sealed record AuthUser(string Uid, string? Name, string? Email);
}
