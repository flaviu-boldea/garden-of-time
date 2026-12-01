using System.ComponentModel;
using Microsoft.SemanticKernel;

namespace GardenOfTime.Web;

public class GardenInfoPlugin(IConfiguration config)
{
    [KernelFunction, Description("Returns information about the Garden of Time (Grădina Timpului) in Buzaiel, Vama Buzăului: description, prices, events, contact.")]
    public string GetGardenInfo() =>
        config["Garden:Info"] ?? "Grădina Timpului (Garden of Time) is a nature retreat in Buzaiel, Vama Buzăului. Entry: adults 30 lei, children 5-14 years 15 lei, children under 5 free. Details: https://gradinatimpului.ro (pages: gradina.html, experiente.html, tarife.html, cum-ajungi.html, contact.html).";

    [KernelFunction, Description("Returns information about the surrounding area: attractions, accommodation, directions.")]
    public string GetAreaInfo() =>
        config["Garden:AreaInfo"] ?? "No area information configured yet. Ask the garden owner.";
}

public class BookingPlugin(BookingService bookings)
{
    [KernelFunction, Description("Checks whether the garden is free on a date (yyyy-MM-dd).")]
    public async Task<string> CheckAvailability(string date) =>
        !DateOnly.TryParse(date, out var d) ? "Invalid date."
        : await bookings.IsAvailableAsync(d) ? "Available" : "Not available";

    [KernelFunction, Description("Creates an event booking once the customer has provided name, email, date (yyyy-MM-dd), event type and number of guests.")]
    public async Task<string> CreateBooking(string name, string email, string date, string eventType, int guests, string? phone = null, string? notes = null)
    {
        if (!DateOnly.TryParse(date, out var d)) return "Invalid date.";
        try
        {
            var b = await bookings.CreateAsync(new BookingRequest(name, email, phone, d, eventType, guests, notes));
            return $"Booking confirmed. Reference: {b.Id}";
        }
        catch (BookingException e)
        {
            return $"Booking failed: {e.Message}";
        }
    }
}
