using Curiosity.Domain;

namespace Curiosity.Data.Mock;

/// <summary>Lažna prijava: "Nastavi s Googleom" odmah prijavljuje probnog korisnika.</summary>
public sealed class MockAuthService : IAuthService
{
    public UserProfile? CurrentUser { get; private set; }

    public event Action? Changed;

    public Task InitializeAsync() => Task.CompletedTask;

    public Task SignInWithGoogleAsync()
    {
        CurrentUser = new UserProfile("Erik", "erik@primjer.hr");
        Changed?.Invoke();
        return Task.CompletedTask;
    }

    public Task SignOutAsync()
    {
        CurrentUser = null;
        Changed?.Invoke();
        return Task.CompletedTask;
    }
}
