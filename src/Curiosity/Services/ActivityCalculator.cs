namespace Curiosity.Services;

/// <summary>Aktivni dani, razine heatmape i niz dana zaredom. Čista logika.</summary>
public static class ActivityCalculator
{
    /// <summary>Heatmapa prikazuje zadnjih 12 tjedana.</summary>
    public const int HeatmapDays = 84;

    /// <summary>Broj poruka u danu → razina boje 0 do 4.</summary>
    public static int Level(int count) => count switch
    {
        <= 0 => 0,
        1 => 1,
        <= 3 => 2,
        <= 5 => 3,
        _ => 4,
    };

    /// <summary>Poruke grupirane po danu u zadanoj vremenskoj zoni (dan = lokalni dan korisnika).</summary>
    public static Dictionary<DateOnly, int> PerDay(IEnumerable<DateTime> utcTimestamps, TimeZoneInfo tz) =>
        utcTimestamps
            .Select(t => DateOnly.FromDateTime(
                TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(t, DateTimeKind.Utc), tz)))
            .GroupBy(d => d)
            .ToDictionary(g => g.Key, g => g.Count());

    /// <summary>Razine za zadnjih 84 dana, od najstarijeg do danas.</summary>
    public static IReadOnlyList<int> HeatmapLevels(IReadOnlyDictionary<DateOnly, int> perDay, DateOnly today)
    {
        var levels = new int[HeatmapDays];
        for (var i = 0; i < HeatmapDays; i++)
        {
            var date = today.AddDays(-(HeatmapDays - 1 - i));
            levels[i] = Level(perDay.GetValueOrDefault(date));
        }
        return levels;
    }

    /// <summary>
    /// Dani zaredom do danas. Ako danas još nema aktivnosti, niz se računa od jučer
    /// (da se niz ne prekida usred dana).
    /// </summary>
    public static int Streak(IReadOnlyDictionary<DateOnly, int> perDay, DateOnly today)
    {
        var day = perDay.GetValueOrDefault(today) > 0 ? today : today.AddDays(-1);
        var streak = 0;
        while (perDay.GetValueOrDefault(day) > 0)
        {
            streak++;
            day = day.AddDays(-1);
        }
        return streak;
    }
}
