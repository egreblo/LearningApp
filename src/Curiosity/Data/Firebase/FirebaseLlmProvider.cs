using System.Text;
using Curiosity.Domain;


namespace Curiosity.Data.Firebase;

/// <summary>
/// Gemini preko Firebase AI Logic: poziv ide izravno iz preglednika, a ključ drži Firebase
/// (zloupotrebu ograničava App Check). Prompti su ovdje; most samo šalje tekst.
/// </summary>
public sealed class FirebaseLlmProvider(FirebaseBridge bridge, FirebaseConfig config) : ILlmProvider
{
    private const int MaxTurnChars = 1500;

    private const string SystemInstruction =
        "Ti si asistent u aplikaciji za svakodnevno učenje. Uvijek odgovaraj na hrvatskom jeziku, " +
        "jasno i činjenično, bez markdowna, naslova i emotikona. Ako nisi siguran, to reci.";

    public string ModelName => config.AiModel;

    public async Task<NewQuestionResult> AskAsync(
        string input, IReadOnlyList<string> existingTopics, CancellationToken ct = default)
    {
        var topics = existingTopics.Count > 0 ? string.Join(", ", existingTopics) : "(još nema)";

        var prompt = $"""
            Korisnik je upisao pitanje ili samo temu: "{input}"

            Postojeće teme korisnika: {topics}.
            Ako pitanje pripada jednoj od njih, u polje "topic" upiši TOČNO taj naziv; inače smisli novi kratki naziv teme (jedna do dvije riječi).

            Vrati JSON s poljima:
            - topic: naziv teme
            - title: kratki naslov pitanja (najviše 60 znakova)
            - short_answer: kratak odgovor, najviše 2 do 3 rečenice
            - resources: do 3 prijedloga za daljnje učenje; svaki ima "title" (naslov), "source" (jedno od: {string.Join(", ", ResourceSearchLinks.Sources)}) i "query" (upit za pretragu na toj stranici). NE navodi URL-ove.
            """;

        var json = await bridge.InvokeAsync<string>("generate", prompt, SystemInstruction, NewQuestionSchema());
        return LlmResponseParser.ParseNewQuestion(json);
    }

    public async Task<string> ElaborateAsync(string question, string shortAnswer, CancellationToken ct = default)
    {
        var prompt = $"""
            Pitanje korisnika: "{question}"
            Kratki odgovor koji je već dan: "{shortAnswer}"

            Napiši detaljniji odgovor koji nadopunjuje kratki (bez ponavljanja): 2 do 3 kratka odlomka, ukupno do 150 riječi.
            Odlomke odvoji praznim redom.
            """;

        return await GenerateTextAsync(prompt);
    }

    public async Task<string> FollowUpAsync(
        IReadOnlyList<ChatTurn> history, string question, CancellationToken ct = default)
    {
        var sb = new StringBuilder("Dosadašnji razgovor:\n");
        foreach (var turn in history)
        {
            var who = turn.Role == MessageRole.User ? "Korisnik" : "Asistent";
            var text = turn.Content.Length > MaxTurnChars ? turn.Content[..MaxTurnChars] + "…" : turn.Content;
            sb.Append(who).Append(": ").AppendLine(text);
        }

        sb.AppendLine().Append("Novo potpitanje korisnika: \"").Append(question).AppendLine("\"")
          .AppendLine().Append("Odgovori na potpitanje u 2 do 4 rečenice, u kontekstu razgovora.");

        return await GenerateTextAsync(sb.ToString());
    }

    private async Task<string> GenerateTextAsync(string prompt)
    {
        var text = (await bridge.InvokeAsync<string>("generate", prompt, SystemInstruction, null)).Trim();
        return text.Length > 0 ? text : throw new LlmFormatException("Model je vratio prazan odgovor.");
    }

    /// <summary>Opis JSON sheme koji most pretvara u Firebase <c>Schema</c>.</summary>
    private static object NewQuestionSchema() => new
    {
        type = "object",
        properties = new Dictionary<string, object>
        {
            ["topic"] = new { type = "string" },
            ["title"] = new { type = "string" },
            ["short_answer"] = new { type = "string" },
            ["resources"] = new
            {
                type = "array",
                items = new
                {
                    type = "object",
                    properties = new Dictionary<string, object>
                    {
                        ["title"] = new { type = "string" },
                        ["source"] = new { type = "string", @enum = ResourceSearchLinks.Sources },
                        ["query"] = new { type = "string" },
                    },
                },
            },
        },
    };
}
