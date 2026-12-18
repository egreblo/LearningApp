using Curiosity.Domain;
using Curiosity.Services;
using Microsoft.AspNetCore.Components;

namespace Curiosity.Pages;

public partial class Home
{
    [Inject] private QuestionService Questions { get; set; } = default!;
    [Inject] private IAuthService Auth { get; set; } = default!;

    private IReadOnlyList<HistoryGroup>? _groups;

    private string Initial => Auth.CurrentUser?.Initial ?? "?";

    protected override async Task OnInitializedAsync() =>
        _groups = await Questions.GetHistoryAsync();
}
