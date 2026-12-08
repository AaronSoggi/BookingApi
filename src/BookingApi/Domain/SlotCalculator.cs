namespace BookingApi.Domain;

public readonly record struct TimeRange(DateTime Start, DateTime End)
{
    public bool Overlaps(TimeRange other) => Start < other.End && other.Start < End;
}

/// <summary>
/// Works out which start times are free for a service on a given day.
/// Pure logic with no database access, so it is easy to unit test.
/// </summary>
public static class SlotCalculator
{
    /// <param name="date">The day being booked.</param>
    /// <param name="openingHours">Opening hours for that day, or null if the business is closed.</param>
    /// <param name="duration">How long the service takes.</param>
    /// <param name="interval">Gap between candidate start times (e.g. every 15 minutes).</param>
    /// <param name="existingBookings">Confirmed bookings that day.</param>
    /// <param name="now">Current time in the business's local time zone. Slots starting at or before this are not offered.</param>
    public static IReadOnlyList<TimeRange> GetAvailableSlots(
        DateOnly date,
        OpeningHours? openingHours,
        TimeSpan duration,
        TimeSpan interval,
        IEnumerable<TimeRange> existingBookings,
        DateTime now)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(duration, TimeSpan.Zero);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(interval, TimeSpan.Zero);

        if (openingHours is null || openingHours.ClosesAt <= openingHours.OpensAt)
        {
            return [];
        }

        var opens = date.ToDateTime(openingHours.OpensAt);
        var closes = date.ToDateTime(openingHours.ClosesAt);
        var booked = existingBookings.ToList();
        var slots = new List<TimeRange>();

        for (var start = opens; start + duration <= closes; start += interval)
        {
            var candidate = new TimeRange(start, start + duration);

            if (candidate.Start <= now)
            {
                continue;
            }

            if (booked.Any(candidate.Overlaps))
            {
                continue;
            }

            slots.Add(candidate);
        }

        return slots;
    }
}
