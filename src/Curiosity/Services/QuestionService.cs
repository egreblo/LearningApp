using Curiosity.Domain;

namespace Curiosity.Services;

/// <summary>Tok pitanja: novo pitanje, Elaboriraj, potpitanje i povijest.</summary>
public sealed class QuestionService(IThreadRepository repository, ILlmProvider llm, TimeProvider clock)
{
    /// <summary>Koliko zadnjih poruka šaljemo LLM-u kao kontekst potpitanja.</summary>
    public const int MaxContextTurns = 8;

    public async Task<IReadOnlyList<HistoryGroup>> GetHistoryAsync(CancellationToken ct = default)
    {
        var items = await repository.GetSummariesAsync(ct);
        return HistoryGrouper.Group(items, clock.GetUtcNow().UtcDateTime, clock.LocalTimeZone);
    }

    public Task<ThreadDetail?> GetThreadAsync(Guid id, CancellationToken ct = default) =>
        repository.GetThreadAsync(id, ct);

    /// <summary>Novo pitanje: jedan LLM poziv, razvrstavanje u temu, spremanje pitanja i kratkog odgovora.</summary>
    public async Task<Guid> AskAsync(string input, CancellationToken ct = default)
    {
        input = input.Trim();
        if (input.Length == 0) throw new ArgumentException("Pitanje je prazno.", nameof(input));

        var topics = (await repository.GetTopicsAsync(ct)).Select(t => t.Name).ToList();
        var answer = await llm.AskAsync(input, topics, ct);

        var topic = await repository.GetOrCreateTopicAsync(answer.Topic, ct);
        var thread = await repository.CreateThreadAsync(topic.Id, answer.Title, ct);

        await repository.AddMessageAsync(thread.Id, MessageRole.User, MessageKind.Question, input, null, [], ct);
        await repository.AddMessageAsync(
            thread.Id, MessageRole.Assistant, MessageKind.Short, answer.ShortAnswer, llm.ModelName,
            ResourceMapper.ToResources(answer.Resources), ct);

        return thread.Id;
    }

    /// <summary>Elaboriraj: zaseban poziv; ako dulji odgovor već postoji, ne zove se ponovno.</summary>
    public async Task<ThreadDetail> ElaborateAsync(Guid threadId, CancellationToken ct = default)
    {
        var detail = await LoadAsync(threadId, ct);
        if (detail.Messages.Any(m => m.Kind == MessageKind.Long)) return detail;

        var question = detail.Messages.First(m => m.Kind == MessageKind.Question);
        var shortAnswer = detail.Messages.First(m => m.Kind == MessageKind.Short);

        var text = await llm.ElaborateAsync(question.Content, shortAnswer.Content, ct);
        await repository.AddMessageAsync(
            threadId, MessageRole.Assistant, MessageKind.Long, text, llm.ModelName, [], ct);

        return await LoadAsync(threadId, ct);
    }

    /// <summary>Potpitanje u istom threadu, uz ograničenu povijest kao kontekst.</summary>
    public async Task<ThreadDetail> FollowUpAsync(Guid threadId, string question, CancellationToken ct = default)
    {
        question = question.Trim();
        if (question.Length == 0) throw new ArgumentException("Potpitanje je prazno.", nameof(question));

        var detail = await LoadAsync(threadId, ct);
        var history = detail.Messages
            .TakeLast(MaxContextTurns)
            .Select(m => new ChatTurn(m.Role, m.Content))
            .ToList();

        var text = await llm.FollowUpAsync(history, question, ct);

        await repository.AddMessageAsync(threadId, MessageRole.User, MessageKind.Followup, question, null, [], ct);
        await repository.AddMessageAsync(
            threadId, MessageRole.Assistant, MessageKind.Followup, text, llm.ModelName, [], ct);

        return await LoadAsync(threadId, ct);
    }

    private async Task<ThreadDetail> LoadAsync(Guid threadId, CancellationToken ct) =>
        await repository.GetThreadAsync(threadId, ct)
        ?? throw new InvalidOperationException("Pitanje nije pronađeno.");
}
