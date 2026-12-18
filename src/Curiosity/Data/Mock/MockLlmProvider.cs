using Curiosity.Domain;

namespace Curiosity.Data.Mock;

/// <summary>
/// Lažni LLM za razvoj ekrana: vraća unaprijed pripremljen tekst nakon kratke stanke.
/// Pravi odgovori dolaze kad se spoji Gemini preko Supabase Edge Function.
/// </summary>
public sealed class MockLlmProvider : ILlmProvider
{
    private static readonly TimeSpan Latency = TimeSpan.FromMilliseconds(600);

    public string ModelName => "mock";

    public async Task<NewQuestionResult> AskAsync(
        string input, IReadOnlyList<string> existingTopics, CancellationToken ct = default)
    {
        await Task.Delay(Latency, ct);

        var topic = existingTopics.FirstOrDefault(t => input.Contains(t, StringComparison.OrdinalIgnoreCase))
                    ?? "Općenito";
        var title = input.Length <= 60 ? input : input[..57].TrimEnd() + "…";

        return new NewQuestionResult(
            topic,
            title,
            $"Ovo je probni odgovor na „{input}”. Pravi, kratki odgovor od 2 do 3 rečenice stiže kad se spoji LLM.",
            [new SuggestedResource(
                "Pretraga na Wikipediji",
                "https://hr.wikipedia.org/w/index.php?search=" + Uri.EscapeDataString(input))]);
    }

    public async Task<string> ElaborateAsync(string question, string shortAnswer, CancellationToken ct = default)
    {
        await Task.Delay(Latency, ct);
        return $"Ovo je probni dulji odgovor na „{question}”. Ovdje bi stajalo objašnjenje s više pojedinosti.\n" +
               "Drugi odlomak bi donio primjere, kontekst i povezane pojmove.";
    }

    public async Task<string> FollowUpAsync(
        IReadOnlyList<ChatTurn> history, string question, CancellationToken ct = default)
    {
        await Task.Delay(Latency, ct);
        return $"Ovo je probni odgovor na potpitanje „{question}” (kontekst: {history.Count} poruka).";
    }
}
