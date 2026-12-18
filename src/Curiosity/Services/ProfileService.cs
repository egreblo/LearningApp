using Curiosity.Domain;

namespace Curiosity.Services;

/// <summary>Statistika profila računa se upitima, bez posebnih tablica.</summary>
public sealed class ProfileService(IThreadRepository repository, TimeProvider clock)
{
    // Dovoljno unatrag za duge nizove; heatmapa koristi samo zadnjih 84 dana.
    private const int LookbackDays = 400;

    public sealed record Overview(
        ProfileStats Stats,
        IReadOnlyList<int> HeatmapLevels,
        IReadOnlyList<Topic> Interests);

    public async Task<Overview> GetOverviewAsync(CancellationToken ct = default)
    {
        var tz = clock.LocalTimeZone;
        var nowUtc = clock.GetUtcNow().UtcDateTime;
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(nowUtc, tz));

        var questions = (await repository.GetSummariesAsync(ct)).Count;
        var topics = (await repository.GetTopicsAsync(ct)).Count;
        var timestamps = await repository.GetActivityTimestampsAsync(nowUtc.AddDays(-LookbackDays), ct);

        var perDay = ActivityCalculator.PerDay(timestamps, tz);
        var stats = new ProfileStats(questions, topics, ActivityCalculator.Streak(perDay, today));
        var levels = ActivityCalculator.HeatmapLevels(perDay, today);
        var interests = await repository.GetInterestsAsync(ct);

        return new Overview(stats, levels, interests);
    }

    public async Task AddInterestAsync(string name, CancellationToken ct = default)
    {
        name = name.Trim();
        if (name.Length == 0) return;
        var topic = await repository.GetOrCreateTopicAsync(name, ct);
        await repository.AddInterestAsync(topic.Id, ct);
    }
}
