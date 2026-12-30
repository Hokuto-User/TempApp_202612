namespace RoomBooking.Tests;

public class RecurrenceTests
{
    static DateOnly D(string s) => DateOnly.Parse(s);
    static string Expand(Recurrence r, string start) =>
        string.Join(" ", r.Expand(D(start)).Select(d => d.ToString("MM-dd")));

    [Fact]
    public void Weekdays_SkipsWeekend() => // 2027-01-07 は木曜
        Assert.Equal("01-07 01-08 01-11 01-12", Expand(new(RecurrenceType.Weekdays, D("2027-01-12")), "2027-01-07"));

    [Fact]
    public void Biweekly_CountsWeeksFromMonday() => // 木曜開始、隔週の月・木
        Assert.Equal("01-07 01-18 01-21 02-01",
            Expand(new(RecurrenceType.Weekly, D("2027-02-03"), 2, [1, 4]), "2027-01-07"));

    [Fact]
    public void MonthlyDate_UsesLastDayInShortMonths() =>
        Assert.Equal("01-31 02-28 03-31 04-30",
            Expand(new(RecurrenceType.MonthlyDate, D("2027-04-30")), "2027-01-31"));

    [Fact]
    public void MonthlyWeekday_KeepsNthWeekday() => // 第2火曜
        Assert.Equal("01-12 02-09 03-09",
            Expand(new(RecurrenceType.MonthlyWeekday, D("2027-03-31")), "2027-01-12"));
}
