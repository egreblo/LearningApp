using System.Text.Json;
using Curiosity.Domain;


namespace Curiosity.Data.Firebase;

public sealed class LlmFormatException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>Čita i provjerava JSON koji model vraća za novo pitanje. Čista logika, bez JS-a.</summary>
public static class LlmResponseParser
{
    private const int MaxResources = 3;

    public static NewQuestionResult ParseNewQuestion(string json)
    {
        JsonElement root;
        try
        {
            root = JsonDocument.Parse(json).RootElement;
        }
        catch (JsonException e)
        {
            throw new LlmFormatException("Odgovor modela nije valjan JSON.", e);
        }

        if (root.ValueKind != JsonValueKind.Object) throw new LlmFormatException("Odgovor modela nije objekt.");

        var topic = Required(root, "topic");
        var title = Required(root, "title");
        var shortAnswer = Required(root, "short_answer");

        var resources = new List<SuggestedResource>();
        if (root.TryGetProperty("resources", out var list) && list.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in list.EnumerateArray().Take(MaxResources))
            {
                var link = ResourceSearchLinks.Build(
                    Optional(item, "source"), Optional(item, "query"), Optional(item, "title"));
                if (link is not null) resources.Add(link);
            }
        }

        return new NewQuestionResult(topic, title, shortAnswer, resources);
    }

    private static string Required(JsonElement obj, string name)
    {
        var value = Optional(obj, name).Trim();
        return value.Length > 0 ? value : throw new LlmFormatException($"Nedostaje polje „{name}”.");
    }

    private static string Optional(JsonElement obj, string name) =>
        obj.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";
}
