namespace Curiosity.Domain;

/// <summary>
/// Pohrana pitanja, tema i poruka. Zasad je implementira in-memory mock,
/// kasnije Supabase (Postgres + Row Level Security). Sva vremena su UTC.
/// </summary>
public interface IThreadRepository
{
    /// <summary>Sva pitanja korisnika, najnovija prva.</summary>
    Task<IReadOnlyList<ThreadSummary>> GetSummariesAsync(CancellationToken ct = default);

    Task<ThreadDetail?> GetThreadAsync(Guid id, CancellationToken ct = default);

    /// <summary>Vrati postojeću temu korisnika (bez obzira na velika/mala slova) ili stvori novu.</summary>
    Task<Topic> GetOrCreateTopicAsync(string name, CancellationToken ct = default);

    Task<IReadOnlyList<Topic>> GetTopicsAsync(CancellationToken ct = default);

    Task<QuestionThread> CreateThreadAsync(Guid topicId, string title, CancellationToken ct = default);

    /// <summary>Doda poruku i osvježi <c>updated_at</c> threada.</summary>
    Task<Message> AddMessageAsync(
        Guid threadId,
        MessageRole role,
        MessageKind kind,
        string content,
        string? model,
        IReadOnlyList<Resource> resources,
        CancellationToken ct = default);

    /// <summary>Vremena svih poruka od zadanog trenutka; iz njih se računaju aktivni dani i niz.</summary>
    Task<IReadOnlyList<DateTime>> GetActivityTimestampsAsync(DateTime sinceUtc, CancellationToken ct = default);

    Task<IReadOnlyList<Topic>> GetInterestsAsync(CancellationToken ct = default);

    Task AddInterestAsync(Guid topicId, CancellationToken ct = default);
}
