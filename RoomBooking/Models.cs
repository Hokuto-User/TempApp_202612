using Microsoft.EntityFrameworkCore;

namespace RoomBooking;

/// <summary>appsettings.json の "Booking" セクション。</summary>
public class BookingOptions
{
    public int OpenHour { get; set; } = 8;
    public int CloseHour { get; set; } = 20;
    public List<Room> Rooms { get; set; } = [];
}

public class Room
{
    /// <summary>予約データと紐づくため、運用開始後は変更しないこと(名前は変更可)。</summary>
    public int Id { get; set; }
    public string Name { get; set; } = "";
}

public class Reservation
{
    public int Id { get; set; }
    public int RoomId { get; set; }
    public required string Title { get; set; }
    public required string Organizer { get; set; }
    public DateOnly Date { get; set; }
    public TimeOnly Start { get; set; }
    public TimeOnly End { get; set; }

    /// <summary>定期予約なら、同じ定期予約の全回で共通のID。単発予約は null。</summary>
    public Guid? SeriesId { get; set; }
}

public class BookingDb(DbContextOptions<BookingDb> options) : DbContext(options)
{
    public DbSet<Reservation> Reservations => Set<Reservation>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Reservation>().HasIndex(r => new { r.RoomId, r.Date });
        b.Entity<Reservation>().HasIndex(r => r.SeriesId);
    }
}

public record ReservationInput(
    int RoomId, string? Title, string? Organizer, DateOnly Date, TimeOnly Start, TimeOnly End,
    Recurrence? Recurrence = null, bool SkipConflicts = false);

public record CreateResult(int Created, List<DateOnly> Skipped);

public record ErrorResult(string Message, List<Reservation>? Conflicts = null, bool CanSkip = false);
