using System.ComponentModel.DataAnnotations;
using BookingApi.Domain;

namespace BookingApi.Contracts;

// ----- Services -----

public record ServiceDto(int Id, string Name, string? Description, int DurationMinutes, decimal Price);

public record SaveServiceRequest
{
    [Required, StringLength(100, MinimumLength = 2)]
    public required string Name { get; init; }

    [StringLength(500)]
    public string? Description { get; init; }

    [Range(5, 480)]
    public int DurationMinutes { get; init; }

    [Range(0, 10_000)]
    public decimal Price { get; init; }
}

// ----- Opening hours & availability -----

public record OpeningHoursDto(DayOfWeek DayOfWeek, TimeOnly OpensAt, TimeOnly ClosesAt);

public record SlotDto(DateTime Start, DateTime End);

public record AvailabilityDto(int ServiceId, DateOnly Date, IReadOnlyList<SlotDto> Slots);

// ----- Bookings -----

public record CreateBookingRequest
{
    [Range(1, int.MaxValue)]
    public int ServiceId { get; init; }

    /// <summary>Start time in the business's local time, e.g. "2026-01-07T09:30:00". Pick one from the availability endpoint.</summary>
    public DateTime Start { get; init; }

    [Required, StringLength(100, MinimumLength = 2)]
    public required string CustomerName { get; init; }

    [Required, EmailAddress, StringLength(254)]
    public required string CustomerEmail { get; init; }
}

public record CancelBookingRequest
{
    /// <summary>Must match the email the booking was made with.</summary>
    [Required, EmailAddress]
    public required string CustomerEmail { get; init; }
}

public record BookingDto(
    string Reference,
    int ServiceId,
    string ServiceName,
    string CustomerName,
    string CustomerEmail,
    DateTime Start,
    DateTime End,
    BookingStatus Status);

public record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => PageSize == 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
}

internal static class MappingExtensions
{
    public static ServiceDto ToDto(this Service s) =>
        new(s.Id, s.Name, s.Description, s.DurationMinutes, s.Price);

    public static OpeningHoursDto ToDto(this OpeningHours o) =>
        new(o.DayOfWeek, o.OpensAt, o.ClosesAt);

    public static BookingDto ToDto(this Booking b, string serviceName) =>
        new(b.Reference, b.ServiceId, serviceName, b.CustomerName, b.CustomerEmail, b.Start, b.End, b.Status);
}
