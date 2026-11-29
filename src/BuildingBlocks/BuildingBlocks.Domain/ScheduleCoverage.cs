namespace BuildingBlocks.Domain;

public readonly record struct DailyWindow(DayOfWeek Day, TimeOnly StartLocal, TimeOnly EndLocal);

public static class ScheduleCoverage
{
    public static bool Covers(IEnumerable<DailyWindow> windows, DateTime startUtc, DateTime endUtc, string timeZoneId)
    {
        ArgumentNullException.ThrowIfNull(windows);
        if (endUtc <= startUtc)
        {
            return false;
        }

        var zone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        var startLocal = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(startUtc, DateTimeKind.Utc), zone);
        var endLocal = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(endUtc, DateTimeKind.Utc), zone);
        if (startLocal.Date != endLocal.Date)
        {
            return false;
        }

        var match = windows.Where(item => item.Day == startLocal.DayOfWeek).ToArray();
        if (match.Length == 0)
        {
            return false;
        }
        var startTime = TimeOnly.FromDateTime(startLocal);
        var endTime = TimeOnly.FromDateTime(endLocal);
        return startTime >= match[0].StartLocal && endTime <= match[0].EndLocal;
    }

    public static bool IsSuperset(IEnumerable<string> owned, IEnumerable<string> required)
    {
        var ownedSet = owned.Select(code => code.Trim().ToUpperInvariant()).ToHashSet(StringComparer.Ordinal);
        return required.All(code => ownedSet.Contains(code.Trim().ToUpperInvariant()));
    }
}
