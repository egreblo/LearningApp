using Curiosity.Domain;
using Curiosity.Services;

namespace Curiosity.Tests;

public class HistoryGrouperTests
{
    private static readonly TimeZoneInfo Zagreb = TimeZoneInfo.FindSystemTimeZoneById("Europe/Zagreb");

    // Petak 18.12.2026. u 12:00 UTC (13:00 u Zagrebu).
    private static readonly DateTime Now = new(2026, 12, 18, 12, 0, 0, DateTimeKind.Utc);

    private static ThreadSummary Item(string title, DateTime updatedUtc) =>
        new(Guid.NewGuid(), title, "Tema", "isječak", updatedUtc);

    [Fact]
    public void Groups_into_today_yesterday_and_earlier_in_that_order()
    {
        var items = new[]
        {
            Item("stari", Now.AddDays(-3)),
            Item("jučer", Now.AddDays(-1)),
            Item("danas", Now.AddHours(-1)),
        };

        var groups = HistoryGrouper.Group(items, Now, Zagreb);

        Assert.Equal(["Danas", "Jučer", "Ranije"], groups.Select(g => g.Label));
    }

    [Fact]
    public void Omits_empty_groups()
    {
        var groups = HistoryGrouper.Group([Item("danas", Now.AddHours(-1))], Now, Zagreb);

        Assert.Single(groups);
        Assert.Equal("Danas", groups[0].Label);
    }

    [Fact]
    public void Newest_first_within_a_group_and_time_is_shown_in_local_time()
    {
        var items = new[]
        {
            Item("ranije", new DateTime(2026, 12, 18, 8, 5, 0, DateTimeKind.Utc)),   // 09:05
            Item("kasnije", new DateTime(2026, 12, 18, 11, 20, 0, DateTimeKind.Utc)), // 12:20
        };

        var rows = HistoryGrouper.Group(items, Now, Zagreb)[0].Rows;

        Assert.Equal(["kasnije", "ranije"], rows.Select(r => r.Item.Title));
        Assert.Equal(["12:20", "09:05"], rows.Select(r => r.WhenLabel));
    }

    [Fact]
    public void Earlier_this_week_shows_weekday_and_older_shows_date()
    {
        var items = new[]
        {
            Item("ponedjeljak", new DateTime(2026, 12, 14, 10, 0, 0, DateTimeKind.Utc)),
            Item("davno", new DateTime(2026, 11, 2, 10, 0, 0, DateTimeKind.Utc)),
        };

        var rows = HistoryGrouper.Group(items, Now, Zagreb)[0].Rows;

        Assert.Equal("pon", rows[0].WhenLabel);
        Assert.Equal("02.11.", rows[1].WhenLabel);
    }

    [Fact]
    public void A_message_just_after_local_midnight_counts_as_today()
    {
        // 23:30 UTC 17.12. je 00:30 18.12. u Zagrebu, dakle "Danas".
        var items = new[] { Item("kasna noć", new DateTime(2026, 12, 17, 23, 30, 0, DateTimeKind.Utc)) };

        var groups = HistoryGrouper.Group(items, Now, Zagreb);

        Assert.Equal("Danas", groups[0].Label);
    }
}
