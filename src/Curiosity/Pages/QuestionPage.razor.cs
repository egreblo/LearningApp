using Curiosity.Domain;
using Curiosity.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Curiosity.Pages;

public partial class QuestionPage
{
    private const string GenericError = "Nešto je pošlo po zlu. Pokušaj ponovno.";

    [Parameter] public Guid? Id { get; set; }

    [Inject] private QuestionService Questions { get; set; } = default!;
    [Inject] private NavigationManager Navigation { get; set; } = default!;
    [Inject] private IJSRuntime Js { get; set; } = default!;

    private ThreadDetail? _detail;
    private ElementReference _chat;
    private string _input = "";
    private string? _error;
    private bool _loading;
    private bool _busy;
    private bool _showLong;
    private bool _scrollToEnd;

    private Message? Question => _detail?.Messages.FirstOrDefault(m => m.Kind == MessageKind.Question);
    private Message? ShortAnswer => _detail?.Messages.FirstOrDefault(m => m.Kind == MessageKind.Short);
    private Message? LongAnswer => _detail?.Messages.FirstOrDefault(m => m.Kind == MessageKind.Long);
    private IEnumerable<Message> Followups =>
        _detail?.Messages.Where(m => m.Kind == MessageKind.Followup) ?? [];

    protected override async Task OnParametersSetAsync()
    {
        _error = null;
        _showLong = false;
        _detail = null;

        if (Id is null) return;

        _loading = true;
        try
        {
            _detail = await Questions.GetThreadAsync(Id.Value);
        }
        catch (Exception)
        {
            _error = GenericError;
        }
        finally
        {
            _loading = false;
        }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!_scrollToEnd) return;
        _scrollToEnd = false;
        await Js.InvokeVoidAsync("curiosity.scrollToEnd", _chat);
    }

    private async Task SubmitAsync()
    {
        var text = _input.Trim();
        if (text.Length == 0 || _busy) return;

        _busy = true;
        _error = null;
        try
        {
            if (_detail is null)
            {
                var newId = await Questions.AskAsync(text);
                _input = "";
                Navigation.NavigateTo($"pitanje/{newId}", replace: true);
            }
            else
            {
                _detail = await Questions.FollowUpAsync(_detail.Thread.Id, text);
                _input = "";
            }
        }
        catch (Exception)
        {
            _error = GenericError;
        }
        finally
        {
            _busy = false;
            _scrollToEnd = true; // nakon što se odgovor prikaže
        }
    }

    private async Task ToggleLongAsync()
    {
        if (_detail is null) return;

        if (_showLong)
        {
            _showLong = false;
            return;
        }

        _error = null;
        if (LongAnswer is null)
        {
            _busy = true;
            try
            {
                _detail = await Questions.ElaborateAsync(_detail.Thread.Id);
            }
            catch (Exception)
            {
                _error = GenericError;
                return;
            }
            finally
            {
                _busy = false;
            }
        }

        _showLong = true;
    }

    private static string[] Paragraphs(string text) =>
        text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}
