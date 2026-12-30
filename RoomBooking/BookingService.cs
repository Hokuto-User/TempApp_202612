using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace RoomBooking;

public class BookingService(BookingDb db, IOptions<BookingOptions> options)
{
    private readonly BookingOptions _opt = options.Value;

    public Task<List<Reservation>> ListAsync(DateOnly from, DateOnly to) =>
        db.Reservations.AsNoTracking()
            .Where(r => r.Date >= from && r.Date <= to)
            .OrderBy(r => r.Date).ThenBy(r => r.Start)
            .ToListAsync();

    public async Task<IResult> CreateAsync(ReservationInput input)
    {
        if (Validate(input) is { } error) return Bad(error);

        List<DateOnly> dates = [input.Date];
        if (input.Recurrence is { } rec)
        {
            if (rec.Validate(input.Date) is { } recError) return Bad(recError);
            dates = rec.Expand(input.Date).ToList();
            if (dates.Count == 0) return Bad("指定した期間に該当する日がありません。");
        }

        // SQLite ではトランザクション開始時に書き込みロックを取るため、
        // 空き確認から登録までの間に別の予約が割り込むことはない。
        await using var tx = await db.Database.BeginTransactionAsync();

        var conflicts = await FindConflictsAsync(input, dates);
        var blocked = conflicts.Select(c => c.Date).ToHashSet();
        var free = dates.Where(d => !blocked.Contains(d)).ToList();

        if (blocked.Count > 0 && (!input.SkipConflicts || free.Count == 0))
        {
            var message = input.Recurrence is null
                ? "その時間はすでに予約が入っています。"
                : $"{dates.Count}回のうち{blocked.Count}回は、すでに予約が入っています。";
            return Results.Conflict(new ErrorResult(message, conflicts, CanSkip: free.Count > 0));
        }

        Guid? seriesId = input.Recurrence is null ? null : Guid.NewGuid();
        db.Reservations.AddRange(free.Select(d => new Reservation
        {
            RoomId = input.RoomId,
            Title = input.Title!.Trim(),
            Organizer = input.Organizer!.Trim(),
            Date = d,
            Start = input.Start,
            End = input.End,
            SeriesId = seriesId
        }));
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Results.Ok(new CreateResult(free.Count, blocked.Order().ToList()));
    }

    /// <summary>1件だけ変更する。定期予約の場合もその回だけが変わる。</summary>
    public async Task<IResult> UpdateAsync(int id, ReservationInput input)
    {
        if (Validate(input) is { } error) return Bad(error);

        await using var tx = await db.Database.BeginTransactionAsync();
        var r = await db.Reservations.FindAsync(id);
        if (r is null) return NotFound();

        var conflicts = await FindConflictsAsync(input, [input.Date], exceptId: id);
        if (conflicts.Count > 0)
            return Results.Conflict(new ErrorResult("その時間はすでに予約が入っています。", conflicts));

        r.RoomId = input.RoomId;
        r.Title = input.Title!.Trim();
        r.Organizer = input.Organizer!.Trim();
        r.Date = input.Date;
        r.Start = input.Start;
        r.End = input.End;
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Results.Ok(r);
    }

    /// <param name="scope">one=この回だけ / following=この回以降 / all=すべての回</param>
    public async Task<IResult> DeleteAsync(int id, string scope)
    {
        if (scope is not ("one" or "following" or "all")) return Bad("削除範囲の指定が正しくありません。");

        var r = await db.Reservations.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (r is null) return NotFound();

        var targets = r.SeriesId is null || scope == "one"
            ? db.Reservations.Where(x => x.Id == id)
            : db.Reservations.Where(x => x.SeriesId == r.SeriesId && (scope == "all" || x.Date >= r.Date));
        return Results.Ok(new { deleted = await targets.ExecuteDeleteAsync() });
    }

    private async Task<List<Reservation>> FindConflictsAsync(
        ReservationInput input, List<DateOnly> dates, int? exceptId = null)
    {
        DateOnly from = dates[0], to = dates[^1];
        var sameRoom = await db.Reservations.AsNoTracking()
            .Where(r => r.RoomId == input.RoomId && r.Date >= from && r.Date <= to && r.Id != exceptId)
            .ToListAsync();
        var set = dates.ToHashSet();
        // 終了時刻ちょうどに次の予約が始まるのは重複ではない。
        return sameRoom
            .Where(r => set.Contains(r.Date) && r.Start < input.End && input.Start < r.End)
            .OrderBy(r => r.Date).ThenBy(r => r.Start)
            .ToList();
    }

    private string? Validate(ReservationInput i)
    {
        if (_opt.Rooms.All(r => r.Id != i.RoomId)) return "会議室を選んでください。";
        if (string.IsNullOrWhiteSpace(i.Title)) return "用件を入力してください。";
        if (string.IsNullOrWhiteSpace(i.Organizer)) return "予約者を入力してください。";
        if (i.Title.Length > 100 || i.Organizer.Length > 50) return "用件は100文字、予約者は50文字以内にしてください。";
        if (i.Date < DateOnly.FromDateTime(DateTime.Now)) return "過去の日付には予約できません。";
        if (i.Start >= i.End) return "終了時刻は開始時刻より後にしてください。";
        if (!IsQuarter(i.Start) || !IsQuarter(i.End)) return "時刻は15分単位で指定してください。";
        if (i.Start.ToTimeSpan() < TimeSpan.FromHours(_opt.OpenHour) || i.End.ToTimeSpan() > TimeSpan.FromHours(_opt.CloseHour))
            return $"予約できるのは{_opt.OpenHour}:00〜{_opt.CloseHour}:00です。";
        return null;
    }

    private static bool IsQuarter(TimeOnly t) => t.Ticks % TimeSpan.FromMinutes(15).Ticks == 0;
    private static IResult Bad(string message) => Results.BadRequest(new ErrorResult(message));
    private static IResult NotFound() =>
        Results.NotFound(new ErrorResult("この予約は見つかりません。すでに削除された可能性があります。"));
}
