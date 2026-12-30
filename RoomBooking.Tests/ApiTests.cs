using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;

namespace RoomBooking.Tests;

public sealed class ApiTests : IDisposable
{
    readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"booking-{Guid.NewGuid():N}.db");
    readonly WebApplicationFactory<Program> _factory;
    readonly HttpClient _http;
    // 常に未来の月曜日
    readonly DateOnly _monday;

    public ApiTests()
    {
        _factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(b => b.UseSetting("ConnectionStrings:Default", $"Data Source={_dbPath}"));
        _http = _factory.CreateClient();
        var d = DateOnly.FromDateTime(DateTime.Now).AddDays(7);
        while (d.DayOfWeek != DayOfWeek.Monday) d = d.AddDays(1);
        _monday = d;
    }

    public void Dispose()
    {
        _factory.Dispose();
        SqliteConnection.ClearAllPools();
        File.Delete(_dbPath);
    }

    object Body(DateOnly date, string start, string end, int room = 1, object? recurrence = null, bool skip = false) => new
    {
        roomId = room, title = "定例", organizer = "山田", date,
        start = start + ":00", end = end + ":00", recurrence, skipConflicts = skip
    };
    object Weekly(int weeks) => new { type = "weekly", interval = 1, daysOfWeek = new[] { 1 }, until = _monday.AddDays(7 * (weeks - 1)) };
    Task<HttpResponseMessage> Post(object body) => _http.PostAsJsonAsync("/api/reservations", body);
    async Task<List<JsonElement>> List() => (await _http.GetFromJsonAsync<List<JsonElement>>(
        $"/api/reservations?from={_monday:yyyy-MM-dd}&to={_monday.AddDays(100):yyyy-MM-dd}"))!;

    [Theory]
    [InlineData("10:00", "11:00", 1, HttpStatusCode.Conflict)]
    [InlineData("09:30", "10:15", 1, HttpStatusCode.Conflict)]
    [InlineData("10:15", "10:45", 1, HttpStatusCode.Conflict)]
    [InlineData("09:00", "12:00", 1, HttpStatusCode.Conflict)]
    [InlineData("11:00", "12:00", 1, HttpStatusCode.OK)]
    [InlineData("09:00", "10:00", 1, HttpStatusCode.OK)]
    [InlineData("10:00", "11:00", 2, HttpStatusCode.OK)]
    public async Task OverlapIsRejectedOnlyInSameRoom(string start, string end, int room, HttpStatusCode expected)
    {
        (await Post(Body(_monday, "10:00", "11:00"))).EnsureSuccessStatusCode();
        Assert.Equal(expected, (await Post(Body(_monday, start, end, room))).StatusCode);
    }

    [Fact]
    public async Task SimultaneousRequests_OnlyOneWins()
    {
        var results = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => Post(Body(_monday, "10:00", "11:00"))));
        Assert.Equal(1, results.Count(r => r.StatusCode == HttpStatusCode.OK));
        Assert.Equal(9, results.Count(r => r.StatusCode == HttpStatusCode.Conflict));
    }

    [Fact]
    public async Task RecurringConflict_SavesNothingUnlessSkipped()
    {
        (await Post(Body(_monday.AddDays(7), "10:00", "11:00"))).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.Conflict,
            (await Post(Body(_monday, "10:00", "11:00", recurrence: Weekly(4)))).StatusCode);
        Assert.Single(await List());

        (await Post(Body(_monday, "10:00", "11:00", recurrence: Weekly(4), skip: true))).EnsureSuccessStatusCode();
        Assert.Equal(4, (await List()).Count); // 既存1 + 空いていた3回
    }

    [Theory]
    [InlineData("one", 3)]
    [InlineData("following", 1)]
    [InlineData("all", 0)]
    public async Task DeleteScope(string scope, int remaining)
    {
        (await Post(Body(_monday, "10:00", "11:00", recurrence: Weekly(4)))).EnsureSuccessStatusCode();
        var id = (await List())[1].GetProperty("id").GetInt32();
        (await _http.DeleteAsync($"/api/reservations/{id}?scope={scope}")).EnsureSuccessStatusCode();
        Assert.Equal(remaining, (await List()).Count);
    }

    [Fact]
    public async Task Update_IgnoresItselfButNotOthers()
    {
        (await Post(Body(_monday, "10:00", "11:00"))).EnsureSuccessStatusCode();
        (await Post(Body(_monday, "13:00", "14:00"))).EnsureSuccessStatusCode();
        var url = $"/api/reservations/{(await List())[0].GetProperty("id").GetInt32()}";
        Assert.Equal(HttpStatusCode.OK, (await _http.PutAsJsonAsync(url, Body(_monday, "10:30", "11:30"))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await _http.PutAsJsonAsync(url, Body(_monday, "13:30", "14:30"))).StatusCode);
    }

    [Theory]
    [InlineData("11:00", "10:00")]
    [InlineData("10:05", "11:00")]
    [InlineData("07:00", "09:00")]
    [InlineData("19:00", "21:00")]
    public async Task InvalidTimesAreRejected(string start, string end) =>
        Assert.Equal(HttpStatusCode.BadRequest, (await Post(Body(_monday, start, end))).StatusCode);
}
