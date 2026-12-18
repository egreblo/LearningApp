using Curiosity.Data.Mock;
using Curiosity.Domain;
using Curiosity.Services;

namespace Curiosity.Tests;

public class QuestionServiceTests
{
    private static (QuestionService Service, InMemoryThreadRepository Repo, CountingLlm Llm) Create()
    {
        var clock = TimeProvider.System;
        var repo = new InMemoryThreadRepository(clock);
        var llm = new CountingLlm();
        return (new QuestionService(repo, llm, clock), repo, llm);
    }

    [Fact]
    public async Task Ask_creates_a_thread_with_question_and_short_answer_and_links_the_existing_topic()
    {
        var (service, repo, llm) = Create();
        llm.TopicToReturn = "biologija"; // druga velika/mala slova od postojeće teme "Biologija"
        var topicsBefore = (await repo.GetTopicsAsync()).Count;

        var id = await service.AskAsync("  Što je mitoza?  ");

        var detail = await service.GetThreadAsync(id);
        Assert.NotNull(detail);
        Assert.Equal("Biologija", detail.TopicName);
        Assert.Equal(topicsBefore, (await repo.GetTopicsAsync()).Count);
        Assert.Equal(["Što je mitoza?", "kratki odgovor"], detail.Messages.Select(m => m.Content));
        Assert.Equal(MessageKind.Short, detail.Messages[1].Kind);
        Assert.Equal("counting", detail.Messages[1].Model);
    }

    [Fact]
    public async Task Ask_rejects_empty_input()
    {
        var (service, _, _) = Create();

        await Assert.ThrowsAsync<ArgumentException>(() => service.AskAsync("   "));
    }

    [Fact]
    public async Task Elaborate_calls_the_llm_once_and_reuses_the_stored_long_answer()
    {
        var (service, _, llm) = Create();
        var id = await service.AskAsync("Što je mitoza?");

        await service.ElaborateAsync(id);
        var detail = await service.ElaborateAsync(id);

        Assert.Equal(1, llm.ElaborateCalls);
        Assert.Single(detail.Messages, m => m.Kind == MessageKind.Long);
    }

    [Fact]
    public async Task Follow_up_adds_a_user_and_an_assistant_message_and_limits_the_context()
    {
        var (service, _, llm) = Create();
        var id = await service.AskAsync("Što je mitoza?");

        for (var i = 0; i < 6; i++) await service.FollowUpAsync(id, $"potpitanje {i}");
        var detail = await service.FollowUpAsync(id, "zadnje");

        Assert.Equal(2 + 7 * 2, detail.Messages.Count);
        Assert.Equal(QuestionService.MaxContextTurns, llm.LastHistoryCount);
    }

    [Fact]
    public async Task Failed_llm_call_leaves_no_half_saved_thread()
    {
        var (service, repo, llm) = Create();
        llm.Fail = true;
        var before = (await repo.GetSummariesAsync()).Count;

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.AskAsync("Što je mitoza?"));

        Assert.Equal(before, (await repo.GetSummariesAsync()).Count);
    }

    private sealed class CountingLlm : ILlmProvider
    {
        public string ModelName => "counting";
        public string TopicToReturn { get; set; } = "Općenito";
        public bool Fail { get; set; }
        public int ElaborateCalls { get; private set; }
        public int LastHistoryCount { get; private set; }

        public Task<NewQuestionResult> AskAsync(string input, IReadOnlyList<string> existingTopics, CancellationToken ct = default)
        {
            if (Fail) throw new InvalidOperationException("LLM nedostupan");
            return Task.FromResult(new NewQuestionResult(TopicToReturn, input, "kratki odgovor", []));
        }

        public Task<string> ElaborateAsync(string question, string shortAnswer, CancellationToken ct = default)
        {
            ElaborateCalls++;
            return Task.FromResult("dulji odgovor");
        }

        public Task<string> FollowUpAsync(IReadOnlyList<ChatTurn> history, string question, CancellationToken ct = default)
        {
            LastHistoryCount = history.Count;
            return Task.FromResult("odgovor na potpitanje");
        }
    }
}
