using Curiosity.Domain;
using Microsoft.AspNetCore.Components;

namespace Curiosity.Pages;

public partial class Login
{
    [Inject] private IAuthService Auth { get; set; } = default!;

    private bool _busy;

    private async Task SignInAsync()
    {
        _busy = true;
        try
        {
            await Auth.SignInWithGoogleAsync();
        }
        finally
        {
            _busy = false;
        }
    }
}
