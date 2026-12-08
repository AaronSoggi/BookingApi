using BookingApi.Contracts;
using BookingApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace BookingApi.Controllers;

[ApiController]
[Route("api/services")]
[Produces("application/json")]
public class ServicesController(IServiceCatalog catalog, IBookingService bookings) : ControllerBase
{
    /// <summary>Lists the services customers can book.</summary>
    [HttpGet]
    public Task<IReadOnlyList<ServiceDto>> GetAll(CancellationToken ct) => catalog.GetActiveAsync(ct);

    /// <summary>Gets one service.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType<ServiceDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<ServiceDto> Get(int id, CancellationToken ct) => catalog.GetAsync(id, ct);

    /// <summary>Lists free start times for a service on a date, e.g. ?date=2026-01-07.</summary>
    [HttpGet("{id:int}/availability")]
    [ProducesResponseType<AvailabilityDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<AvailabilityDto> GetAvailability(int id, [FromQuery] DateOnly date, CancellationToken ct) =>
        bookings.GetAvailabilityAsync(id, date, ct);
}

[ApiController]
[Route("api/opening-hours")]
[Produces("application/json")]
public class OpeningHoursController(IServiceCatalog catalog) : ControllerBase
{
    /// <summary>Opening hours, Monday first. Days not listed are closed.</summary>
    [HttpGet]
    public Task<IReadOnlyList<OpeningHoursDto>> Get(CancellationToken ct) => catalog.GetOpeningHoursAsync(ct);
}
