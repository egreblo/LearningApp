using System.Globalization;
using System.Text.Json;
using Curiosity.Domain;

namespace Curiosity.Data.Firebase;

/// <summary>
/// Pohrana u Firestoreu. Sve je pod <c>users/{uid}/</c> (most dodaje prefiks):
/// <code>
/// topics/{id}                 name, nameKey
/// threads/{id}                topicId, topicName, title, snippet, createdAt, updatedAt
/// threads/{id}/messages/{id}  role, kind, content, model, createdAt, resources[]
/// activity/{yyyy-MM}          stamps[]  (vremena poruka, za aktivne dane i niz)
/// (dokument korisnika)        interestTopicIds[]
/// </code>
/// Vremena su ISO-8601 UTC stringovi fiksnog oblika, pa se leksikografski sortiraju kao vremena.
/// Naslov teme i isječak odgovora su denormalizirani u thread da popis pitanja treba jedan upit.
/// </summary>
public sealed class FirebaseThreadRepository(FirebaseBridge bridge) : IThreadRepository
{
    private const int MaxThreads = 200;

    public async Task<IReadOnlyList<ThreadSummary>> GetSummariesAsync(CancellationToken ct = default)
    {
        var docs = await bridge.InvokeAsync<JsonElement>("list", "threads",
            new { orderBy = "updatedAt", direction = "desc", limit = MaxThreads });

        return docs.EnumerateArray()
            .Select(d => new ThreadSummary(
                Guid.Parse(Id(d)), Str(d, "title"), Str(d, "topicName"), Str(d, "snippet"), Time(d, "updatedAt")))
            .ToList();
    }

    public async Task<ThreadDetail?> GetThreadAsync(Guid id, CancellationToken ct = default)
    {
        var thread = await bridge.InvokeAsync<JsonElement?>("get", $"threads/{id}");
        if (thread is not { ValueKind: JsonValueKind.Object } t) return null;

        var docs = await bridge.InvokeAsync<JsonElement>("list", $"threads/{id}/messages",
            new { orderBy = "createdAt", direction = "asc" });

        var messages = docs.EnumerateArray().Select(d => ToMessage(id, d)).ToList();
        return new ThreadDetail(ToThread(t), Str(t, "topicName"), messages);
    }

    public async Task<Topic> GetOrCreateTopicAsync(string name, CancellationToken ct = default)
    {
        name = name.Trim();
        var key = name.ToLowerInvariant();

        var found = await bridge.InvokeAsync<JsonElement>("list", "topics",
            new { where = new object[] { "nameKey", "==", key }, limit = 1 });
        if (found.GetArrayLength() > 0)
        {
            var d = found[0];
            return new Topic(Guid.Parse(Id(d)), Str(d, "name"));
        }

        var id = Guid.NewGuid();
        await bridge.InvokeVoidAsync("set", $"topics/{id}", new { name, nameKey = key }, false);
        return new Topic(id, name);
    }

    public async Task<IReadOnlyList<Topic>> GetTopicsAsync(CancellationToken ct = default)
    {
        var docs = await bridge.InvokeAsync<JsonElement>("list", "topics", new { orderBy = "name" });
        return docs.EnumerateArray().Select(d => new Topic(Guid.Parse(Id(d)), Str(d, "name"))).ToList();
    }

    public async Task<QuestionThread> CreateThreadAsync(Guid topicId, string title, CancellationToken ct = default)
    {
        var topic = await bridge.InvokeAsync<JsonElement?>("get", $"topics/{topicId}");
        var topicName = topic is { ValueKind: JsonValueKind.Object } t ? Str(t, "name") : "";

        var id = Guid.NewGuid();
        var now = DateTime.UtcNow;
        await bridge.InvokeVoidAsync("set", $"threads/{id}", new
        {
            topicId = topicId.ToString(),
            topicName,
            title,
            snippet = "",
            createdAt = Iso(now),
            updatedAt = Iso(now),
        }, false);

        return new QuestionThread(id, topicId, title, now, now);
    }

    public async Task<Message> AddMessageAsync(
        Guid threadId, MessageRole role, MessageKind kind, string content, string? model,
        IReadOnlyList<Resource> resources, CancellationToken ct = default)
    {
        var id = Guid.NewGuid();
        var now = DateTime.UtcNow;
        var iso = Iso(now);

        // Thread: uvijek osvježi updatedAt; kratki odgovor je isječak na popisu.
        var threadUpdate = kind == MessageKind.Short
            ? new Dictionary<string, object?> { ["updatedAt"] = iso, ["snippet"] = content }
            : new Dictionary<string, object?> { ["updatedAt"] = iso };

        var ops = new object[]
        {
            new
            {
                op = "set",
                path = $"threads/{threadId}/messages/{id}",
                data = new Dictionary<string, object?>
                {
                    ["role"] = role.ToString().ToLowerInvariant(),
                    ["kind"] = kind.ToString().ToLowerInvariant(),
                    ["content"] = content,
                    ["model"] = model,
                    ["createdAt"] = iso,
                    ["resources"] = resources.Select(r => new { id = r.Id.ToString(), r.Title, r.Url, r.Domain }).ToList(),
                },
            },
            new { op = "update", path = $"threads/{threadId}", data = threadUpdate },
            new
            {
                op = "set",
                path = $"activity/{MonthKey(now)}",
                data = new Dictionary<string, object?> { ["stamps"] = ArrayUnion(iso) },
                merge = true,
            },
        };

        await bridge.InvokeVoidAsync("batch", new object[] { ops });
        return new Message(id, threadId, role, kind, content, model, now, resources);
    }

    public async Task<IReadOnlyList<DateTime>> GetActivityTimestampsAsync(DateTime sinceUtc, CancellationToken ct = default)
    {
        var months = new List<string>();
        var cursor = new DateTime(sinceUtc.Year, sinceUtc.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var end = DateTime.UtcNow;
        while (cursor <= end)
        {
            months.Add(MonthKey(cursor));
            cursor = cursor.AddMonths(1);
        }

        var docs = await Task.WhenAll(months.Select(m => bridge.InvokeAsync<JsonElement?>("get", $"activity/{m}")));

        return docs
            .Where(d => d is { ValueKind: JsonValueKind.Object })
            .SelectMany(d => d!.Value.TryGetProperty("stamps", out var s) && s.ValueKind == JsonValueKind.Array
                ? s.EnumerateArray().Select(x => ParseTime(x.GetString()!))
                : [])
            .Where(t => t >= sinceUtc)
            .ToList();
    }

    public async Task<IReadOnlyList<Topic>> GetInterestsAsync(CancellationToken ct = default)
    {
        var user = await bridge.InvokeAsync<JsonElement?>("get", "");
        if (user is not { ValueKind: JsonValueKind.Object } u ||
            !u.TryGetProperty("interestTopicIds", out var ids) || ids.ValueKind != JsonValueKind.Array)
            return [];

        var wanted = ids.EnumerateArray().Select(x => x.GetString()).ToHashSet();
        return (await GetTopicsAsync(ct)).Where(t => wanted.Contains(t.Id.ToString())).ToList();
    }

    public Task AddInterestAsync(Guid topicId, CancellationToken ct = default) =>
        bridge.InvokeVoidAsync(
            "set", "", new Dictionary<string, object?> { ["interestTopicIds"] = ArrayUnion(topicId.ToString()) }, true);

    // ---- mapiranje ----

    /// <summary>Marker koji most pretvara u Firestore arrayUnion (dodaj u polje bez duplikata).</summary>
    private static Dictionary<string, object?> ArrayUnion(params string[] values) =>
        new() { ["$arrayUnion"] = values };

    private static QuestionThread ToThread(JsonElement d) => new(
        Guid.Parse(Id(d)),
        Guid.TryParse(Str(d, "topicId"), out var topicId) ? topicId : Guid.Empty,
        Str(d, "title"),
        Time(d, "createdAt"),
        Time(d, "updatedAt"));

    private static Message ToMessage(Guid threadId, JsonElement d)
    {
        var resources = new List<Resource>();
        if (d.TryGetProperty("resources", out var list) && list.ValueKind == JsonValueKind.Array)
        {
            resources = list.EnumerateArray()
                .Select(r => new Resource(
                    Guid.TryParse(Str(r, "id"), out var rid) ? rid : Guid.NewGuid(),
                    Str(r, "title"), Str(r, "url"), Str(r, "domain")))
                .ToList();
        }

        var model = d.TryGetProperty("model", out var m) && m.ValueKind == JsonValueKind.String ? m.GetString() : null;
        return new Message(
            Guid.Parse(Id(d)),
            threadId,
            Enum.Parse<MessageRole>(Str(d, "role"), ignoreCase: true),
            Enum.Parse<MessageKind>(Str(d, "kind"), ignoreCase: true),
            Str(d, "content"),
            model,
            Time(d, "createdAt"),
            resources);
    }

    private static string Id(JsonElement d) => d.GetProperty("id").GetString()!;

    private static string Str(JsonElement d, string name) =>
        d.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString()! : "";

    private static DateTime Time(JsonElement d, string name) => ParseTime(Str(d, name));

    private static DateTime ParseTime(string iso) =>
        DateTime.Parse(iso, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal);

    internal static string Iso(DateTime utc) =>
        utc.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture);

    internal static string MonthKey(DateTime utc) =>
        utc.ToUniversalTime().ToString("yyyy-MM", CultureInfo.InvariantCulture);
}
