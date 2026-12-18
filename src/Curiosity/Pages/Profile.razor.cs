using Curiosity.Domain;
using Curiosity.Services;
using Microsoft.AspNetCore.Components;

namespace Curiosity.Pages;

public partial class Profile
{
    [Inject] private ProfileService Profiles { get; set; } = default!;
    [Inject] private IAuthService Auth { get; set; } = default!;

    private ProfileService.Overview? _overview;
    private ElementReference _interestInput;
    private string _newInterest = "";
    private bool _adding;
    private bool _focusInput;

    private UserProfile? User => Auth.CurrentUser;

    protected override async Task OnInitializedAsync() =>
        _overview = await Profiles.GetOverviewAsync();

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!_focusInput) return;
        _focusInput = false;
        await _interestInput.FocusAsync();
    }

    private void StartAdding()
    {
        _adding = true;
        _focusInput = true;
    }

    private async Task AddInterestAsync()
    {
        await Profiles.AddInterestAsync(_newInterest);
        _newInterest = "";
        _adding = false;
        _overview = await Profiles.GetOverviewAsync();
    }

    private Task SignOutAsync() => Auth.SignOutAsync();
}
