namespace Curiosity.Domain;

/// <summary>Prijava korisnika: Firebase Auth (Google) ili mock u demo načinu.</summary>
public interface IAuthService
{
    UserProfile? CurrentUser { get; }

    bool IsSignedIn => CurrentUser is not null;

    /// <summary>Podiže se kad se korisnik prijavi ili odjavi.</summary>
    event Action? Changed;

    /// <summary>Čeka da se utvrdi je li korisnik već prijavljen (npr. iz prethodnog posjeta).</summary>
    Task InitializeAsync();

    Task SignInWithGoogleAsync();

    Task SignOutAsync();
}
