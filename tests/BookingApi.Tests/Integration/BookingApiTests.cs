using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using BookingApi.Contracts;
using BookingApi.Domain;

namespace BookingApi.Tests.Integration;

/// <summary>
/// End-to-end tests through HTTP. The tests share one database, so each one
/// books on its own date to stay independent. The frozen "now" is Monday 5 Jan 2026, 08:00.
/// </summary>
public class BookingApiTests(BookingApiFactory factory) : IClassFixture<BookingApiFactory>
{
    private const int StandardAppointment = 2;  // 30 minutes, seeded
    private const int ExtendedAppointment = 3;  // 60 minutes, seeded

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Lists_the_seeded_services()
    {
        var services = await _client.GetFromJsonAsync<List<ServiceDto>>("/api/services", Json);

        Assert.NotNull(services);
        Assert.Equal(3, services.Count);
    }

    [Fact]
    public async Task Weekday_availability_runs_from_opening_to_last_slot_that_fits()
    {
        var availability = await GetAvailabilityAsync(StandardAppointment, "2026-01-07");

        Assert.Equal(31, availability.Slots.Count);
        Assert.Equal(new DateTime(2026, 1, 7, 9, 0, 0), availability.Slots[0].Start);
    }

    [Fact]
    public async Task Sunday_has_no_availability()
    {
        var availability = await GetAvailabilityAsync(StandardAppointment, "2026-01-11");

        Assert.Empty(availability.Slots);
    }

    [Fact]
    public async Task Past_dates_are_rejected()
    {
        var response = await _client.GetAsync($"/api/services/{StandardAppointment}/availability?date=2026-01-02");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Booking_a_slot_removes_it_and_a_second_booking_gets_409()
    {
        var start = new DateTime(2026, 1, 8, 9, 0, 0);

        var first = await BookAsync(StandardAppointment, start, "first@example.com");
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        var booking = await first.Content.ReadFromJsonAsync<BookingDto>(Json);
        Assert.NotNull(booking);
        Assert.StartsWith("BK-", booking.Reference);
        Assert.Equal(start.AddMinutes(30), booking.End);

        var availability = await GetAvailabilityAsync(StandardAppointment, "2026-01-08");
        Assert.DoesNotContain(availability.Slots, s => s.Start == start);

        var second = await BookAsync(StandardAppointment, start, "second@example.com");
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact]
    public async Task A_long_booking_blocks_shorter_ones_that_overlap_it()
    {
        var tenAm = new DateTime(2026, 1, 13, 10, 0, 0);

        var hour = await BookAsync(ExtendedAppointment, tenAm, "long@example.com");
        Assert.Equal(HttpStatusCode.Created, hour.StatusCode);

        var overlapping = await BookAsync(StandardAppointment, tenAm.AddMinutes(30), "short@example.com");
        Assert.Equal(HttpStatusCode.Conflict, overlapping.StatusCode);
    }

    [Theory]
    [InlineData("2026-01-14T09:05:00")] // not on a 15-minute boundary
    [InlineData("2026-01-14T07:00:00")] // before opening
    [InlineData("2026-01-14T16:45:00")] // would finish after closing
    public async Task Invalid_start_times_are_rejected(string start)
    {
        var response = await BookAsync(StandardAppointment, DateTime.Parse(start), "bad-time@example.com");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Invalid_email_is_rejected()
    {
        var response = await BookAsync(StandardAppointment, new DateTime(2026, 1, 15, 9, 0, 0), "not-an-email");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Unknown_service_returns_404()
    {
        var response = await BookAsync(999, new DateTime(2026, 1, 15, 9, 0, 0), "who@example.com");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Cancelling_needs_the_right_email_and_frees_the_slot()
    {
        var start = new DateTime(2026, 1, 9, 11, 0, 0);
        var created = await BookAsync(StandardAppointment, start, "cancel@example.com");
        var booking = (await created.Content.ReadFromJsonAsync<BookingDto>(Json))!;

        var wrongEmail = await _client.PostAsJsonAsync(
            $"/api/bookings/{booking.Reference}/cancel", new { customerEmail = "someone-else@example.com" }, Json);
        Assert.Equal(HttpStatusCode.NotFound, wrongEmail.StatusCode);

        var cancelled = await _client.PostAsJsonAsync(
            $"/api/bookings/{booking.Reference}/cancel", new { customerEmail = "CANCEL@example.com" }, Json);
        Assert.Equal(HttpStatusCode.OK, cancelled.StatusCode);

        var result = await cancelled.Content.ReadFromJsonAsync<BookingDto>(Json);
        Assert.Equal(BookingStatus.Cancelled, result!.Status);

        var availability = await GetAvailabilityAsync(StandardAppointment, "2026-01-09");
        Assert.Contains(availability.Slots, s => s.Start == start);
    }

    [Fact]
    public async Task Admin_endpoints_need_the_api_key()
    {
        var response = await _client.GetAsync("/api/admin/bookings");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Admin_can_search_bookings_by_date()
    {
        await BookAsync(StandardAppointment, new DateTime(2026, 1, 12, 14, 0, 0), "admin-search@example.com");

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/admin/bookings?date=2026-01-12&pageSize=10");
        request.Headers.Add("X-Api-Key", BookingApiFactory.AdminKey);
        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var page = await response.Content.ReadFromJsonAsync<PagedResult<BookingDto>>(Json);
        Assert.NotNull(page);
        Assert.Single(page.Items);
        Assert.Equal("admin-search@example.com", page.Items[0].CustomerEmail);
    }

    // ----- helpers -----

    private Task<HttpResponseMessage> BookAsync(int serviceId, DateTime start, string email) =>
        _client.PostAsJsonAsync("/api/bookings", new
        {
            serviceId,
            start,
            customerName = "Test Customer",
            customerEmail = email
        }, Json);

    private async Task<AvailabilityDto> GetAvailabilityAsync(int serviceId, string date)
    {
        var availability = await _client.GetFromJsonAsync<AvailabilityDto>(
            $"/api/services/{serviceId}/availability?date={date}", Json);

        return availability!;
    }
}
