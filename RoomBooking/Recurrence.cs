namespace RoomBooking;

public enum RecurrenceType
{
    /// <summary>毎日</summary>
    Daily,
    /// <summary>平日(月〜金)。祝日は考慮しない。</summary>
    Weekdays,
    /// <summary>N週間ごとの指定曜日</summary>
    Weekly,
    /// <summary>毎月同じ日。その日がない月は月末。</summary>
    MonthlyDate,
    /// <summary>毎月第N○曜日。第5がない月は飛ばす。</summary>
    MonthlyWeekday
}

/// <param name="Interval">Weekly のときの週間隔(1=毎週, 2=隔週)</param>
/// <param name="DaysOfWeek">Weekly のときの曜日(0=日 … 6=土)</param>
/// <param name="Until">最終日(この日を含む)</param>
public record Recurrence(RecurrenceType Type, DateOnly Until, int Interval = 1, int[]? DaysOfWeek = null)
{
    public string? Validate(DateOnly start)
    {
        if (!Enum.IsDefined(Type)) return "繰り返しの種類が正しくありません。";
        if (Until < start) return "繰り返しの終了日は開始日以降にしてください。";
        if (Until > start.AddYears(1)) return "繰り返しの期間は1年以内にしてください。";
        if (Type == RecurrenceType.Weekly)
        {
            if (Interval is < 1 or > 4) return "繰り返しの間隔は1〜4週で指定してください。";
            if (DaysOfWeek is not { Length: > 0 } || DaysOfWeek.Any(d => d is < 0 or > 6))
                return "繰り返す曜日を選んでください。";
        }
        return null;
    }

    public IEnumerable<DateOnly> Expand(DateOnly start)
    {
        // 週の始まりは月曜。隔週の「週」はこの単位で数える。
        var firstMonday = start.AddDays(-(((int)start.DayOfWeek + 6) % 7));
        for (var d = start; d <= Until; d = d.AddDays(1))
        {
            var match = Type switch
            {
                RecurrenceType.Daily => true,
                RecurrenceType.Weekdays => d.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday),
                RecurrenceType.Weekly => DaysOfWeek!.Contains((int)d.DayOfWeek)
                    && (d.DayNumber - firstMonday.DayNumber) / 7 % Interval == 0,
                RecurrenceType.MonthlyDate =>
                    d.Day == Math.Min(start.Day, DateTime.DaysInMonth(d.Year, d.Month)),
                RecurrenceType.MonthlyWeekday =>
                    d.DayOfWeek == start.DayOfWeek && (d.Day - 1) / 7 == (start.Day - 1) / 7,
                _ => false
            };
            if (match) yield return d;
        }
    }
}
