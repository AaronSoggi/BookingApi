using System.Security.Cryptography;

namespace BookingApi.Domain;

public enum BookingStatus
{
    Confirmed,
    Cancelled
}

/// <summary>
/// A customer's booking. Start and End are in the business's local time
/// (see <c>Business:TimeZone</c> in config), because that is how both the
/// business and its customers think about appointments.
/// </summary>
public class Booking
{
    private const string ReferenceAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789"; // no 0/O or 1/I

    public int Id { get; set; }

    /// <summary>Short code the customer uses to look up or cancel their booking.</summary>
    public required string Reference { get; set; }

    public int ServiceId { get; set; }
    public Service? Service { get; set; }

    public required string CustomerName { get; set; }
    public required string CustomerEmail { get; set; }

    public DateTime Start { get; set; }
    public DateTime End { get; set; }

    public BookingStatus Status { get; set; } = BookingStatus.Confirmed;
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? CancelledAtUtc { get; set; }

    public static string NewReference() =>
        "BK-" + RandomNumberGenerator.GetString(ReferenceAlphabet, 6);

    public void Cancel(DateTime utcNow)
    {
        if (Status == BookingStatus.Cancelled)
        {
            return;
        }

        Status = BookingStatus.Cancelled;
        CancelledAtUtc = utcNow;
    }
}
