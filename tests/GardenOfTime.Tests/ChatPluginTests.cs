using GardenOfTime.Tests.Specs;
using GardenOfTime.Web;
using Microsoft.Extensions.Configuration;

namespace GardenOfTime.Tests;

public class ChatPluginTests
{
    private static IConfiguration Config(params (string Key, string Value)[] values) =>
        new ConfigurationBuilder().AddInMemoryCollection(values.ToDictionary(v => v.Key, v => (string?)v.Value)).Build();

    private static BookingPlugin Plugin() => new(new BookingService(new InMemoryBookingStore(), TimeProvider.System));
    private static string FutureDate(int days = 30) => DateOnly.FromDateTime(DateTime.UtcNow.AddDays(days)).ToString("yyyy-MM-dd");

    [Fact]
    [Spec("GOT-002.1")]
    public void Garden_info_returns_configured_text() =>
        Assert.Equal("Open daily", new GardenInfoPlugin(Config(("Garden:Info", "Open daily"))).GetGardenInfo());

    [Fact]
    [Spec("GOT-002.2")]
    public void Garden_info_falls_back_to_default() =>
        Assert.Contains("Garden of Time", new GardenInfoPlugin(Config()).GetGardenInfo());

    [Fact]
    [Spec("GOT-002.3")]
    public void Area_info_is_configured_or_reports_not_configured()
    {
        Assert.Equal("Hiking", new GardenInfoPlugin(Config(("Garden:AreaInfo", "Hiking"))).GetAreaInfo());
        Assert.Contains("No area information", new GardenInfoPlugin(Config()).GetAreaInfo());
    }

    [Fact]
    [Spec("GOT-002.4")]
    public async Task Availability_reflects_bookings()
    {
        var p = Plugin();
        var date = FutureDate();
        Assert.Equal("Available", await p.CheckAvailability(date));
        await p.CreateBooking("Ana", "a@b.com", date, "Wedding", 20);
        Assert.Equal("Not available", await p.CheckAvailability(date));
    }

    [Fact]
    [Spec("GOT-002.5")]
    public async Task Invalid_date_is_reported_not_thrown()
    {
        var p = Plugin();
        Assert.Equal("Invalid date.", await p.CheckAvailability("not-a-date"));
        Assert.Equal("Invalid date.", await p.CreateBooking("Ana", "a@b.com", "not-a-date", "Wedding", 20));
    }

    [Fact]
    [Spec("GOT-002.6")]
    public async Task Valid_booking_is_confirmed_and_blocks_date()
    {
        var p = Plugin();
        var date = FutureDate();
        var result = await p.CreateBooking("Ana", "a@b.com", date, "Wedding", 20);
        Assert.StartsWith("Booking confirmed. Reference: ", result);
        Assert.Equal("Not available", await p.CheckAvailability(date));
    }

    [Theory]
    [Spec("GOT-002.7")]
    [InlineData("bad-email", 10, 30)]
    [InlineData("a@b.com", 0, 30)]
    [InlineData("a@b.com", 1000, 30)]
    [InlineData("a@b.com", 10, -5)]
    public async Task Rejected_booking_returns_failure_message(string email, int guests, int days) =>
        Assert.StartsWith("Booking failed: ", await Plugin().CreateBooking("Ana", email, FutureDate(days), "Wedding", guests));

    [Fact]
    [Spec("GOT-002.7")]
    public async Task Double_booking_returns_failure_message()
    {
        var p = Plugin();
        var date = FutureDate();
        await p.CreateBooking("Ana", "a@b.com", date, "Wedding", 20);
        Assert.StartsWith("Booking failed: ", await p.CreateBooking("Bob", "b@b.com", date, "Party", 10));
    }
}
