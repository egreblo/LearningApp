using Curiosity.Domain;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;

namespace Curiosity.Layout;

/// <summary>
/// Čuvar ruta: neprijavljeni korisnik vidi samo /prijava, a prijavljeni ne vidi prijavu.
/// Čeka da se utvrdi stanje prijave, da osvježavanje stranice ne baci prijavljenog korisnika na prijavu.
/// </summary>
public partial class MainLayout : IDisposable
{
    private const string LoginPath = "prijava";

    [Inject] private IAuthService Auth { get; set; } = default!;
    [Inject] private NavigationManager Navigation { get; set; } = default!;

    private bool _ready;
    private bool _allowed;

    protected override async Task OnInitializedAsync()
    {
        Navigation.LocationChanged += OnLocationChanged;
        Auth.Changed += OnAuthChanged;

        await Auth.InitializeAsync();
        _ready = true;
        Evaluate();
    }

    private void OnLocationChanged(object? sender, LocationChangedEventArgs e) => Refresh();

    private void OnAuthChanged() => Refresh();

    private void Refresh()
    {
        if (!_ready) return;
        Evaluate();
        StateHasChanged();
    }

    private void Evaluate()
    {
        var path = Navigation.ToBaseRelativePath(Navigation.Uri);
        var onLogin = path.StartsWith(LoginPath, StringComparison.OrdinalIgnoreCase);

        if (!Auth.IsSignedIn && !onLogin)
        {
            _allowed = false;
            Navigation.NavigateTo(LoginPath, replace: true);
        }
        else if (Auth.IsSignedIn && onLogin)
        {
            _allowed = false;
            Navigation.NavigateTo("", replace: true);
        }
        else
        {
            _allowed = true;
        }
    }

    public void Dispose()
    {
        Navigation.LocationChanged -= OnLocationChanged;
        Auth.Changed -= OnAuthChanged;
    }
}
