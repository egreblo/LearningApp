using Curiosity.Services;

namespace Curiosity.Tests;

public class ActivityCalculatorTests
{
    private static readonly DateOnly Today = new(2026, 12, 18);

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 1)]
    [InlineData(2, 2)]
    [InlineData(3, 2)]
    [InlineData(4, 3)]
    [InlineData(5, 3)]
    [InlineData(6, 4)]
    [InlineData(40, 4)]
    public void Level_maps_message_count_to_0_to_4(int count, int expected) =>
        Assert.Equal(expected, ActivityCalculator.Level(count));

    [Fact]
    public void Streak_counts_consecutive_days_ending_today()
    {
        var perDay = new Dictionary<DateOnly, int>
        {
            [Today] = 1,
            [Today.AddDays(-1)] = 2,
            [Today.AddDays(-2)] = 1,
            [Today.AddDays(-4)] = 3, // rupa prekida niz
        };

        Assert.Equal(3, ActivityCalculator.Streak(perDay, Today));
    }

    [Fact]
    public void Streak_starts_from_yesterday_when_today_has_no_activity_yet()
    {
        var perDay = new Dictionary<DateOnly, int>
        {
            [Today.AddDays(-1)] = 1,
            [Today.AddDays(-2)] = 1,
        };

        Assert.Equal(2, ActivityCalculator.Streak(perDay, Today));
    }

    [Fact]
    public void Streak_is_zero_after_a_missed_day()
    {
        var perDay = new Dictionary<DateOnly, int> { [Today.AddDays(-2)] = 5 };

        Assert.Equal(0, ActivityCalculator.Streak(perDay, Today));
    }

    [Fact]
    public void HeatmapLevels_has_84_entries_oldest_first_and_today_last()
    {
        var perDay = new Dictionary<DateOnly, int>
        {
            [Today] = 6,
            [Today.AddDays(-83)] = 1,
            [Today.AddDays(-84)] = 9, // izvan raspona
        };

        var levels = ActivityCalculator.HeatmapLevels(perDay, Today);

        Assert.Equal(84, levels.Count);
        Assert.Equal(1, levels[0]);
        Assert.Equal(4, levels[83]);
    }

    [Fact]
    public void PerDay_groups_by_the_users_local_day()
    {
        // 23:30 UTC je već sljedeći dan u Zagrebu (zima, UTC+1).
        var zagreb = TimeZoneInfo.FindSystemTimeZoneById("Europe/Zagreb");
        var stamps = new[]
        {
            new DateTime(2026, 12, 17, 23, 30, 0, DateTimeKind.Utc),
            new DateTime(2026, 12, 18, 10, 0, 0, DateTimeKind.Utc),
        };

        var perDay = ActivityCalculator.PerDay(stamps, zagreb);

        Assert.Equal(2, perDay[new DateOnly(2026, 12, 18)]);
        Assert.False(perDay.ContainsKey(new DateOnly(2026, 12, 17)));
    }
}
