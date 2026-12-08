using BookingApi.Domain;

namespace BookingApi.Tests.Unit;

public class SlotCalculatorTests
{
    private static readonly DateOnly Day = new(2026, 1, 7); // a Wednesday
    private static readonly TimeSpan HalfHour = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan Quarter = TimeSpan.FromMinutes(15);
    private static readonly DateTime DayBefore = new(2026, 1, 6, 12, 0, 0);

    private static readonly OpeningHours NineToFive = new()
    {
        DayOfWeek = DayOfWeek.Wednesday,
        OpensAt = new TimeOnly(9, 0),
        ClosesAt = new TimeOnly(17, 0)
    };

    private static DateTime At(int hour, int minute) => Day.ToDateTime(new TimeOnly(hour, minute));

    [Fact]
    public void Closed_day_has_no_slots()
    {
        var slots = SlotCalculator.GetAvailableSlots(Day, null, HalfHour, Quarter, [], DayBefore);

        Assert.Empty(slots);
    }

    [Fact]
    public void Open_day_offers_every_interval_that_fits_before_closing()
    {
        var slots = SlotCalculator.GetAvailableSlots(Day, NineToFive, HalfHour, Quarter, [], DayBefore);

        // 09:00 to 16:30 every 15 minutes = 31 slots. 16:45 would finish after closing.
        Assert.Equal(31, slots.Count);
        Assert.Equal(At(9, 0), slots[0].Start);
        Assert.Equal(At(16, 30), slots[^1].Start);
        Assert.Equal(At(17, 0), slots[^1].End);
    }

    [Fact]
    public void Slots_overlapping_an_existing_booking_are_removed()
    {
        var existing = new[] { new TimeRange(At(10, 0), At(10, 30)) };

        var starts = SlotCalculator.GetAvailableSlots(Day, NineToFive, HalfHour, Quarter, existing, DayBefore)
            .Select(s => s.Start)
            .ToList();

        Assert.Contains(At(9, 30), starts);      // ends exactly when the booking starts: fine
        Assert.DoesNotContain(At(9, 45), starts); // would run into it
        Assert.DoesNotContain(At(10, 0), starts);
        Assert.DoesNotContain(At(10, 15), starts);
        Assert.Contains(At(10, 30), starts);      // starts exactly when it ends: fine
    }

    [Fact]
    public void Slots_in_the_past_are_not_offered()
    {
        var now = At(12, 0);

        var slots = SlotCalculator.GetAvailableSlots(Day, NineToFive, HalfHour, Quarter, [], now);

        Assert.Equal(At(12, 15), slots[0].Start);
    }

    [Fact]
    public void Service_longer_than_opening_hours_has_no_slots()
    {
        var slots = SlotCalculator.GetAvailableSlots(Day, NineToFive, TimeSpan.FromHours(9), Quarter, [], DayBefore);

        Assert.Empty(slots);
    }
}
