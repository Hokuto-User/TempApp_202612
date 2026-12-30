using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using RoomBooking;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Default");
if (string.IsNullOrEmpty(connectionString))
{
    var dataDir = Path.Combine(builder.Environment.ContentRootPath, "App_Data");
    Directory.CreateDirectory(dataDir);
    connectionString = $"Data Source={Path.Combine(dataDir, "booking.db")}";
}

builder.Services.Configure<BookingOptions>(builder.Configuration.GetSection("Booking"));
builder.Services.AddDbContext<BookingDb>(o => o.UseSqlite(connectionString));
builder.Services.AddScoped<BookingService>();
builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
    scope.ServiceProvider.GetRequiredService<BookingDb>().Database.EnsureCreated();

app.UseDefaultFiles();
app.UseStaticFiles();

var api = app.MapGroup("/api");
api.MapGet("/config", (IOptions<BookingOptions> o) => o.Value);
api.MapGet("/reservations", (DateOnly from, DateOnly to, BookingService s) => s.ListAsync(from, to));
api.MapPost("/reservations", (ReservationInput input, BookingService s) => s.CreateAsync(input));
api.MapPut("/reservations/{id:int}", (int id, ReservationInput input, BookingService s) => s.UpdateAsync(id, input));
api.MapDelete("/reservations/{id:int}", (int id, BookingService s, string scope = "one") => s.DeleteAsync(id, scope));

app.Run();

public partial class Program;
