using BookingApi.Options;
using Microsoft.Extensions.Options;

namespace BookingApi.Infrastructure;

/// <summary>
/// Gives "now" in the business's local time. Wraps <see cref="TimeProvider"/>
/// so tests can freeze the clock.
/// </summary>
public class BusinessClock(TimeProvider timeProvider, IOptions<BusinessOptions> options)
{
    private readonly TimeZoneInfo _timeZone = TimeZoneInfo.FindSystemTimeZoneById(options.Value.TimeZone);

    public DateTime UtcNow => timeProvider.GetUtcNow().UtcDateTime;

    public DateTime LocalNow => TimeZoneInfo.ConvertTimeFromUtc(UtcNow, _timeZone);

    public DateOnly Today => DateOnly.FromDateTime(LocalNow);

    /// <summary>
    /// Accepts a time from a client. Times with no offset are treated as business-local;
    /// UTC times are converted so a client sending "Z" still gets the right slot.
    /// </summary>
    public DateTime ToLocal(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => TimeZoneInfo.ConvertTimeFromUtc(value, _timeZone),
        DateTimeKind.Local => TimeZoneInfo.ConvertTime(value, _timeZone),
        _ => value
    };
}
