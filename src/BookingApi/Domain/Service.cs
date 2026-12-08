namespace BookingApi.Domain;

/// <summary>
/// Something a customer can book, e.g. "Haircut – 30 minutes – £25".
/// </summary>
public class Service
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public string? Description { get; set; }
    public int DurationMinutes { get; set; }
    public decimal Price { get; set; }

    /// <summary>Inactive services stay in the database so past bookings still point at them.</summary>
    public bool IsActive { get; set; } = true;

    public List<Booking> Bookings { get; set; } = [];
}
