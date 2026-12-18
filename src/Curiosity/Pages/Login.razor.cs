using Curiosity.Domain;
using Microsoft.AspNetCore.Components;

namespace Curiosity.Pages;

public partial class Login
{
    [Inject] private IAuthService Auth { get; set; } = default!;

    private bool _busy;
    private string? _error;

    private async Task SignInAsync()
    {
        _busy = true;
        _error = null;
        try
        {
            await Auth.SignInWithGoogleAsync();
        }
        catch (Exception)
        {
            // Zatvoren skočni prozor, blokiran popup ili neispravna konfiguracija.
            _error = "Prijava nije uspjela. Provjeri da preglednik ne blokira skočne prozore i pokušaj ponovno.";
        }
        finally
        {
            _busy = false;
        }
    }
}
