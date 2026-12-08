using BookingApi.Contracts;
using BookingApi.Domain;
using BookingApi.Infrastructure;
using BookingApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace BookingApi.Controllers;

/// <summary>Endpoints for the business owner. All require the X-Api-Key header.</summary>
[ApiController]
[Route("api/admin")]
[AdminApiKey]
[Produces("application/json")]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
public class AdminController(IServiceCatalog catalog, IBookingService bookings) : ControllerBase
{
    /// <summary>Searches bookings, optionally by date and status. Paged, ordered by start time.</summary>
    [HttpGet("bookings")]
    public Task<PagedResult<BookingDto>> GetBookings(
        [FromQuery] DateOnly? date,
        [FromQuery] BookingStatus? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default) =>
        bookings.SearchAsync(date, status, page, pageSize, ct);

    /// <summary>Cancels any booking by reference.</summary>
    [HttpPost("bookings/{reference}/cancel")]
    [ProducesResponseType<BookingDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<BookingDto> CancelBooking(string reference, CancellationToken ct) =>
        bookings.CancelAsAdminAsync(reference, ct);

    /// <summary>Adds a new service.</summary>
    [HttpPost("services")]
    [ProducesResponseType<ServiceDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ServiceDto>> CreateService(SaveServiceRequest request, CancellationToken ct)
    {
        var service = await catalog.CreateAsync(request, ct);
        return CreatedAtAction(nameof(ServicesController.Get), "Services", new { id = service.Id }, service);
    }

    /// <summary>Updates a service. Existing bookings keep their original times.</summary>
    [HttpPut("services/{id:int}")]
    [ProducesResponseType<ServiceDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<ServiceDto> UpdateService(int id, SaveServiceRequest request, CancellationToken ct) =>
        catalog.UpdateAsync(id, request, ct);

    /// <summary>Stops a service being bookable. Past and existing bookings are kept.</summary>
    [HttpDelete("services/{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeactivateService(int id, CancellationToken ct)
    {
        await catalog.DeactivateAsync(id, ct);
        return NoContent();
    }
}
