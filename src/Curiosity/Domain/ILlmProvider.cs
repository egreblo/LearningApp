namespace Curiosity.Domain;

/// <summary>
/// Jedino mjesto kroz koje aplikacija zove LLM. Pružatelj se mijenja zamjenom
/// implementacije u DI-ju, bez diranja ostatka aplikacije.
/// </summary>
public interface ILlmProvider
{
    /// <summary>Naziv modela; sprema se u <c>messages.model</c>.</summary>
    string ModelName { get; }

    /// <summary>Novo pitanje: jedan poziv koji vraća temu, naslov, kratki odgovor i resurse.</summary>
    Task<NewQuestionResult> AskAsync(
        string input,
        IReadOnlyList<string> existingTopics,
        CancellationToken ct = default);

    /// <summary>Elaboriraj: dulji odgovor na temelju pitanja i kratkog odgovora.</summary>
    Task<string> ElaborateAsync(
        string question,
        string shortAnswer,
        CancellationToken ct = default);

    /// <summary>Potpitanje u istom threadu, uz ograničenu povijest kao kontekst.</summary>
    Task<string> FollowUpAsync(
        IReadOnlyList<ChatTurn> history,
        string question,
        CancellationToken ct = default);
}

public sealed record ChatTurn(MessageRole Role, string Content);

public sealed record SuggestedResource(string Title, string Url);

public sealed record NewQuestionResult(
    string Topic,
    string Title,
    string ShortAnswer,
    IReadOnlyList<SuggestedResource> Resources);
