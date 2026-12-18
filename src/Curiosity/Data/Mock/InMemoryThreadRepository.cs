using Curiosity.Domain;

namespace Curiosity.Data.Mock;

/// <summary>
/// Privremena pohrana u memoriji (nestaje osvježavanjem stranice), napunjena primjerima iz dizajna.
/// Zamjenjuje se Supabase implementacijom bez promjena u servisima i ekranima.
/// </summary>
public sealed class InMemoryThreadRepository : IThreadRepository
{
    private readonly TimeProvider _clock;
    private readonly List<Topic> _topics = [];
    private readonly List<QuestionThread> _threads = [];
    private readonly List<Message> _messages = [];
    private readonly List<Guid> _interestIds = [];
    private readonly List<DateTime> _syntheticActivity = [];

    public InMemoryThreadRepository(TimeProvider clock)
    {
        _clock = clock;
        Seed();
    }

    public Task<IReadOnlyList<ThreadSummary>> GetSummariesAsync(CancellationToken ct = default)
    {
        IReadOnlyList<ThreadSummary> result = _threads
            .OrderByDescending(t => t.UpdatedAt)
            .Select(t => new ThreadSummary(
                t.Id,
                t.Title,
                TopicName(t.TopicId),
                _messages.FirstOrDefault(m => m.ThreadId == t.Id && m.Kind == MessageKind.Short)?.Content ?? "",
                t.UpdatedAt))
            .ToList();
        return Task.FromResult(result);
    }

    public Task<ThreadDetail?> GetThreadAsync(Guid id, CancellationToken ct = default)
    {
        var thread = _threads.FirstOrDefault(t => t.Id == id);
        if (thread is null) return Task.FromResult<ThreadDetail?>(null);

        var messages = _messages.Where(m => m.ThreadId == id).OrderBy(m => m.CreatedAt).ToList();
        return Task.FromResult<ThreadDetail?>(new ThreadDetail(thread, TopicName(thread.TopicId), messages));
    }

    public Task<Topic> GetOrCreateTopicAsync(string name, CancellationToken ct = default) =>
        Task.FromResult(GetOrCreateTopic(name));

    private Topic GetOrCreateTopic(string name)
    {
        name = name.Trim();
        var existing = _topics.FirstOrDefault(t => string.Equals(t.Name, name, StringComparison.OrdinalIgnoreCase));
        if (existing is not null) return existing;

        var topic = new Topic(Guid.NewGuid(), name);
        _topics.Add(topic);
        return topic;
    }

    public Task<IReadOnlyList<Topic>> GetTopicsAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Topic>>(_topics.ToList());

    public Task<QuestionThread> CreateThreadAsync(Guid topicId, string title, CancellationToken ct = default)
    {
        var now = Now();
        var thread = new QuestionThread(Guid.NewGuid(), topicId, title, now, now);
        _threads.Add(thread);
        return Task.FromResult(thread);
    }

    public Task<Message> AddMessageAsync(
        Guid threadId, MessageRole role, MessageKind kind, string content, string? model,
        IReadOnlyList<Resource> resources, CancellationToken ct = default) =>
        Task.FromResult(Add(threadId, role, kind, content, model, resources, Now()));

    public Task<IReadOnlyList<DateTime>> GetActivityTimestampsAsync(DateTime sinceUtc, CancellationToken ct = default)
    {
        IReadOnlyList<DateTime> result = _messages.Select(m => m.CreatedAt)
            .Concat(_syntheticActivity)
            .Where(t => t >= sinceUtc)
            .ToList();
        return Task.FromResult(result);
    }

    public Task<IReadOnlyList<Topic>> GetInterestsAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Topic>>(
            _interestIds.Select(id => _topics.First(t => t.Id == id)).ToList());

    public Task AddInterestAsync(Guid topicId, CancellationToken ct = default)
    {
        if (!_interestIds.Contains(topicId)) _interestIds.Add(topicId);
        return Task.CompletedTask;
    }

    private DateTime Now() => _clock.GetUtcNow().UtcDateTime;

    private string TopicName(Guid topicId) => _topics.First(t => t.Id == topicId).Name;

    private Message Add(
        Guid threadId, MessageRole role, MessageKind kind, string content, string? model,
        IReadOnlyList<Resource> resources, DateTime at)
    {
        var message = new Message(Guid.NewGuid(), threadId, role, kind, content, model, at, resources);
        _messages.Add(message);

        var index = _threads.FindIndex(t => t.Id == threadId);
        _threads[index] = _threads[index] with { UpdatedAt = at };
        return message;
    }

    // ---- Primjeri iz dizajna ----

    private void Seed()
    {
        var now = Now();

        SeedThread("Kako radi fotosinteza?", "Biologija", now.AddHours(-1),
            "Fotosinteza je proces kojim biljke pretvaraju svjetlost, vodu i ugljikov dioksid u glukozu i kisik. " +
            "Odvija se u kloroplastima, a ključnu ulogu ima klorofil koji upija svjetlost.",
            "Proces ima dvije faze. U svjetlosnoj fazi energija svjetlosti stvara ATP i NADPH, a voda se razgrađuje " +
            "i oslobađa kisik. U Calvinovom ciklusu ta se energija koristi za vezanje CO₂ u šećere.\n" +
            "Brzina fotosinteze ovisi o jakosti svjetlosti, koncentraciji CO₂ i temperaturi.",
            ("Fotosinteza na Wikipediji", "https://hr.wikipedia.org/w/index.php?search=Fotosinteza"),
            ("Photosynthesis (Britannica)", "https://www.britannica.com/search?query=photosynthesis"),
            ("Fotosinteza (Khan Academy)", "https://www.khanacademy.org/search?page_search_query=fotosinteza"));

        SeedThread("Zašto je nebo plavo?", "Fizika", now.AddHours(-5),
            "Plava svjetlost se najviše raspršuje u atmosferi jer ima kraću valnu duljinu od crvene. " +
            "Zato nebo vidimo plavo, a pri zalasku sunca, kad svjetlost prijeđe dulji put, crveno.", null,
            ("Rayleighovo raspršenje na Wikipediji", "https://hr.wikipedia.org/w/index.php?search=Rayleighovo+raspr%C5%A1enje"));

        SeedThread("Razlika između TCP i UDP", "Programiranje", now.AddDays(-1).AddHours(-2),
            "TCP jamči isporuku i redoslijed paketa, ali je sporiji zbog potvrda. " +
            "UDP je brži jer ništa ne jamči, pa se koristi za video, igre i DNS.", null,
            ("TCP na Wikipediji", "https://hr.wikipedia.org/w/index.php?search=Transmission+Control+Protocol"));

        SeedThread("Što je entropija?", "Fizika", now.AddDays(-1).AddHours(-5),
            "Entropija je mjera nereda ili broja mogućih mikrostanja sustava. " +
            "U izoliranom sustavu ona se s vremenom povećava, što je sadržaj drugog zakona termodinamike.", null,
            ("Entropija na Wikipediji", "https://hr.wikipedia.org/w/index.php?search=Entropija"));

        SeedThread("Kako rade cjepiva?", "Biologija", now.AddDays(-3),
            "Cjepiva uče imunološki sustav prepoznati uzročnika bez da se razboli. " +
            "Tijelo stvori protutijela i stanice pamćenja pa na pravu infekciju reagira brže.", null,
            ("Cjepivo na Wikipediji", "https://hr.wikipedia.org/w/index.php?search=Cjepivo"));

        SeedThread("Tko je bio Nikola Tesla?", "Povijest", now.AddDays(-3).AddHours(-2),
            "Nikola Tesla (1856. do 1943.) bio je izumitelj i inženjer, poznat po radu na izmjeničnoj struji, " +
            "indukcijskom motoru i bežičnom prijenosu energije.", null,
            ("Nikola Tesla na Wikipediji", "https://hr.wikipedia.org/w/index.php?search=Nikola+Tesla"));

        // Zadnjih 6 dana aktivnosti i raniji dani za heatmapu (primjer iz dizajna).
        string[] interests = ["Biologija", "Fizika", "Programiranje", "Povijest"];
        foreach (var name in interests)
        {
            var topic = _topics.First(t => t.Name == name);
            _interestIds.Add(topic.Id);
        }

        var today = now.Date;
        int[] counts = [0, 1, 2, 4, 6];
        for (var i = 0; i < HeatmapDays; i++)
        {
            var r = (i * 37 + 11) % 9;
            var level = r < 3 ? 0 : r < 5 ? 1 : r < 7 ? 2 : r == 7 ? 3 : 4;
            if (i > 77) level = Math.Max(level, 2);

            var day = today.AddDays(-(HeatmapDays - 1 - i)).AddHours(12);
            for (var c = 0; c < counts[level]; c++) _syntheticActivity.Add(day.AddMinutes(c));
        }
    }

    private const int HeatmapDays = 84;

    private void SeedThread(
        string title, string topicName, DateTime at, string shortAnswer, string? longAnswer,
        params (string Title, string Url)[] resources)
    {
        var topic = GetOrCreateTopic(topicName);
        var thread = new QuestionThread(Guid.NewGuid(), topic.Id, title, at, at);
        _threads.Add(thread);

        Add(thread.Id, MessageRole.User, MessageKind.Question, title, null, [], at);

        var mapped = resources
            .Select(r => new Resource(Guid.NewGuid(), r.Title, r.Url, new Uri(r.Url).Host.Replace("www.", "")))
            .ToList();
        Add(thread.Id, MessageRole.Assistant, MessageKind.Short, shortAnswer, "mock", mapped, at.AddSeconds(2));

        if (longAnswer is not null)
            Add(thread.Id, MessageRole.Assistant, MessageKind.Long, longAnswer, "mock", [], at.AddSeconds(30));
    }
}
