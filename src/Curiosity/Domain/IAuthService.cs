namespace Curiosity.Domain;

/// <summary>Prijava korisnika. Zasad mock; kasnije Supabase Auth (Google OAuth).</summary>
public interface IAuthService
{
    UserProfile? CurrentUser { get; }

    bool IsSignedIn => CurrentUser is not null;

    /// <summary>Podiže se kad se korisnik prijavi ili odjavi.</summary>
    event Action? Changed;

    Task SignInWithGoogleAsync();

    Task SignOutAsync();
}
