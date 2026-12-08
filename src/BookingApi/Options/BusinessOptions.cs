using System.ComponentModel.DataAnnotations;

namespace BookingApi.Options;

public class BusinessOptions
{
    public const string SectionName = "Business";

    [Required]
    public string Name { get; set; } = "Demo Studio";

    /// <summary>IANA time zone, e.g. "Europe/London". Booking times are stored in this local time.</summary>
    [Required]
    public string TimeZone { get; set; } = "Europe/London";

    /// <summary>Gap between bookable start times.</summary>
    [Range(5, 120)]
    public int SlotIntervalMinutes { get; set; } = 15;

    /// <summary>How far ahead customers can book.</summary>
    [Range(1, 365)]
    public int MaxDaysAhead { get; set; } = 60;
}

public class AdminOptions
{
    public const string SectionName = "Admin";

    /// <summary>
    /// Key required in the X-Api-Key header for /api/admin endpoints.
    /// Set it with user secrets locally and an app setting in Azure. Never commit a real key.
    /// </summary>
    public string? ApiKey { get; set; }
}
