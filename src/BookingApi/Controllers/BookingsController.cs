using BookingApi.Contracts;
using BookingApi.Infrastructure;
using BookingApi.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace BookingApi.Controllers;

[ApiController]
[Route("api/bookings")]
[Produces("application/json")]
public class BookingsController(IBookingService bookings) : ControllerBase
{
    /// <summary>Books a slot. Returns 409 if someone else got there first.</summary>
    [HttpPost]
    [EnableRateLimiting(RateLimitPolicies.Bookings)]
    [ProducesResponseType<BookingDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<BookingDto>> Create(CreateBookingRequest request, CancellationToken ct)
    {
        var booking = await bookings.CreateAsync(request, ct);

        // Location deliberately leaves out the email so it doesn't end up in logs.
        return Created($"/api/bookings/{booking.Reference}", booking);
    }

    /// <summary>Looks up a booking. The email must match the one used to book.</summary>
    [HttpGet("{reference}")]
    [ProducesResponseType<BookingDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<BookingDto> Get(string reference, [FromQuery] string email, CancellationToken ct) =>
        bookings.GetForCustomerAsync(reference, email, ct);

    /// <summary>Cancels a booking. The email must match the one used to book.</summary>
    [HttpPost("{reference}/cancel")]
    [ProducesResponseType<BookingDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<BookingDto> Cancel(string reference, CancelBookingRequest request, CancellationToken ct) =>
        bookings.CancelForCustomerAsync(reference, request.CustomerEmail, ct);
}
