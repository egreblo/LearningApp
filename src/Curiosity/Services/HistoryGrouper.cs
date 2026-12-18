using System.Globalization;
using Curiosity.Domain;

namespace Curiosity.Services;

public sealed record HistoryRow(ThreadSummary Item, string WhenLabel);

public sealed record HistoryGroup(string Label, IReadOnlyList<HistoryRow> Rows);

/// <summary>Grupira pitanja po danima: Danas, Jučer, Ranije. Čista logika, bez ovisnosti o UI-ju.</summary>
public static class HistoryGrouper
{
    // Indeks = (int)DayOfWeek, tjedan počinje nedjeljom.
    private static readonly string[] Weekdays = ["ned", "pon", "uto", "sri", "čet", "pet", "sub"];

    public static IReadOnlyList<HistoryGroup> Group(
        IEnumerable<ThreadSummary> items,
        DateTime nowUtc,
        TimeZoneInfo tz)
    {
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(AsUtc(nowUtc), tz));

        var todayRows = new List<HistoryRow>();
        var yesterday = new List<HistoryRow>();
        var earlier = new List<HistoryRow>();

        foreach (var item in items.OrderByDescending(i => i.UpdatedAt))
        {
            var local = TimeZoneInfo.ConvertTimeFromUtc(AsUtc(item.UpdatedAt), tz);
            var date = DateOnly.FromDateTime(local);

            if (date >= today)
                todayRows.Add(new HistoryRow(item, local.ToString("HH:mm", CultureInfo.InvariantCulture)));
            else if (date == today.AddDays(-1))
                yesterday.Add(new HistoryRow(item, local.ToString("HH:mm", CultureInfo.InvariantCulture)));
            else
                earlier.Add(new HistoryRow(item, EarlierLabel(date, today)));
        }

        var groups = new List<HistoryGroup>();
        if (todayRows.Count > 0) groups.Add(new HistoryGroup("Danas", todayRows));
        if (yesterday.Count > 0) groups.Add(new HistoryGroup("Jučer", yesterday));
        if (earlier.Count > 0) groups.Add(new HistoryGroup("Ranije", earlier));
        return groups;
    }

    private static string EarlierLabel(DateOnly date, DateOnly today) =>
        today.DayNumber - date.DayNumber < 7
            ? Weekdays[(int)date.DayOfWeek]
            : date.ToString("dd.MM.", CultureInfo.InvariantCulture);

    private static DateTime AsUtc(DateTime value) => DateTime.SpecifyKind(value, DateTimeKind.Utc);
}
