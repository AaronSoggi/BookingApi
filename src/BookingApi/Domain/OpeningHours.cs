namespace BookingApi.Domain;

/// <summary>
/// When the business is open on a given day of the week.
/// A day with no row is a closed day.
/// </summary>
public class OpeningHours
{
    public int Id { get; set; }
    public DayOfWeek DayOfWeek { get; set; }
    public TimeOnly OpensAt { get; set; }
    public TimeOnly ClosesAt { get; set; }
}
