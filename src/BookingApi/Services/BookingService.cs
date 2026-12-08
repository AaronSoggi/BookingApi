using System.Data;
using BookingApi.Contracts;
using BookingApi.Data;
using BookingApi.Domain;
using BookingApi.Infrastructure;
using BookingApi.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace BookingApi.Services;

public interface IBookingService
{
    Task<AvailabilityDto> GetAvailabilityAsync(int serviceId, DateOnly date, CancellationToken ct);
    Task<BookingDto> CreateAsync(CreateBookingRequest request, CancellationToken ct);
    Task<BookingDto> GetForCustomerAsync(string reference, string email, CancellationToken ct);
    Task<BookingDto> CancelForCustomerAsync(string reference, string email, CancellationToken ct);
    Task<BookingDto> CancelAsAdminAsync(string reference, CancellationToken ct);
    Task<PagedResult<BookingDto>> SearchAsync(DateOnly? date, BookingStatus? status, int page, int pageSize, CancellationToken ct);
}

/// <summary>
/// Booking rules. The business has one bookable resource (one person or room),
/// so two bookings can never overlap, whatever the service.
/// </summary>
public class BookingService(
    BookingDbContext db,
    BusinessClock clock,
    IEmailSender emailSender,
    IOptions<BusinessOptions> options,
    ILogger<BookingService> logger) : IBookingService
{
    private readonly BusinessOptions _options = options.Value;

    public async Task<AvailabilityDto> GetAvailabilityAsync(int serviceId, DateOnly date, CancellationToken ct)
    {
        var service = await FindBookableServiceAsync(serviceId, ct);
        EnsureDateIsBookable(date);

        var (_, free) = await CalculateSlotsAsync(service, date, ct);

        return new AvailabilityDto(serviceId, date, free.Select(s => new SlotDto(s.Start, s.End)).ToList());
    }

    public async Task<BookingDto> CreateAsync(CreateBookingRequest request, CancellationToken ct)
    {
        var service = await FindBookableServiceAsync(request.ServiceId, ct);
        var start = clock.ToLocal(request.Start);
        var date = DateOnly.FromDateTime(start);
        EnsureDateIsBookable(date);

        // SQL Server is set up to retry on transient errors (common on Azure SQL), and EF Core
        // requires our own transaction to run inside that retry strategy.
        var strategy = db.Database.CreateExecutionStrategy();

        var booking = await strategy.ExecuteAsync(async () =>
        {
            db.ChangeTracker.Clear(); // start clean if this is a retry

            // Serializable stops two requests both seeing the slot as free and both booking it.
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);

            var (all, free) = await CalculateSlotsAsync(service, date, ct);

            if (!all.Any(s => s.Start == start))
            {
                throw new BookingRuleException(
                    $"{start:yyyy-MM-dd HH:mm} isn't a bookable start time. It must be in the future, within opening hours, " +
                    $"and on a {_options.SlotIntervalMinutes}-minute boundary. Use the availability endpoint to get valid times.");
            }

            if (!free.Any(s => s.Start == start))
            {
                throw new ConflictException("Sorry, that slot has just been taken. Please choose another time.");
            }

            var newBooking = new Booking
            {
                Reference = Booking.NewReference(),
                ServiceId = service.Id,
                CustomerName = request.CustomerName.Trim(),
                CustomerEmail = request.CustomerEmail.Trim(),
                Start = start,
                End = start.AddMinutes(service.DurationMinutes),
                CreatedAtUtc = clock.UtcNow
            };

            db.Bookings.Add(newBooking);
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);

            return newBooking;
        });

        logger.LogInformation("Booking {Reference} created for service {ServiceId} at {Start}", booking.Reference, service.Id, booking.Start);

        await TrySendEmailAsync(
            booking.CustomerEmail,
            $"Booking confirmed: {booking.Reference}",
            $"Hi {booking.CustomerName},\n\nYour {service.Name} is booked for {booking.Start:dddd d MMMM yyyy 'at' HH:mm}.\n" +
            $"Your reference is {booking.Reference}.\n\n{_options.Name}",
            ct);

        return booking.ToDto(service.Name);
    }

    public async Task<BookingDto> GetForCustomerAsync(string reference, string email, CancellationToken ct)
    {
        var booking = await FindForCustomerAsync(reference, email, ct);
        return booking.ToDto(booking.Service!.Name);
    }

    public async Task<BookingDto> CancelForCustomerAsync(string reference, string email, CancellationToken ct)
    {
        var booking = await FindForCustomerAsync(reference, email, ct);
        return await CancelAsync(booking, ct);
    }

    public async Task<BookingDto> CancelAsAdminAsync(string reference, CancellationToken ct)
    {
        var booking = await db.Bookings.Include(b => b.Service)
            .FirstOrDefaultAsync(b => b.Reference == reference, ct)
            ?? throw new NotFoundException($"Booking {reference} was not found.");

        return await CancelAsync(booking, ct);
    }

    public async Task<PagedResult<BookingDto>> SearchAsync(DateOnly? date, BookingStatus? status, int page, int pageSize, CancellationToken ct)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = db.Bookings.AsNoTracking();

        if (date is { } day)
        {
            var dayStart = day.ToDateTime(TimeOnly.MinValue);
            var dayEnd = dayStart.AddDays(1);
            query = query.Where(b => b.Start >= dayStart && b.Start < dayEnd);
        }

        if (status is { } s)
        {
            query = query.Where(b => b.Status == s);
        }

        var total = await query.CountAsync(ct);

        var items = await query
            .OrderBy(b => b.Start)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(b => new BookingDto(
                b.Reference, b.ServiceId, b.Service!.Name, b.CustomerName, b.CustomerEmail, b.Start, b.End, b.Status))
            .ToListAsync(ct);

        return new PagedResult<BookingDto>(items, page, pageSize, total);
    }

    // ----- helpers -----

    private async Task<Service> FindBookableServiceAsync(int serviceId, CancellationToken ct) =>
        await db.Services.AsNoTracking().FirstOrDefaultAsync(s => s.Id == serviceId && s.IsActive, ct)
            ?? throw new NotFoundException($"Service {serviceId} was not found.");

    private void EnsureDateIsBookable(DateOnly date)
    {
        var today = clock.Today;

        if (date < today)
        {
            throw new BookingRuleException("That date is in the past.");
        }

        if (date > today.AddDays(_options.MaxDaysAhead))
        {
            throw new BookingRuleException($"Bookings can only be made up to {_options.MaxDaysAhead} days ahead.");
        }
    }

    /// <summary>
    /// Returns every valid start time for the day (ignoring other bookings) and the ones still free.
    /// Having both lets <see cref="CreateAsync"/> tell "invalid time" (400) apart from "already taken" (409).
    /// </summary>
    private async Task<(IReadOnlyList<TimeRange> All, IReadOnlyList<TimeRange> Free)> CalculateSlotsAsync(
        Service service, DateOnly date, CancellationToken ct)
    {
        var dayOfWeek = date.DayOfWeek;
        var hours = await db.OpeningHours.AsNoTracking().FirstOrDefaultAsync(o => o.DayOfWeek == dayOfWeek, ct);

        var dayStart = date.ToDateTime(TimeOnly.MinValue);
        var dayEnd = dayStart.AddDays(1);

        var existing = await db.Bookings
            .AsNoTracking()
            .Where(b => b.Status == BookingStatus.Confirmed && b.Start < dayEnd && b.End > dayStart)
            .Select(b => new TimeRange(b.Start, b.End))
            .ToListAsync(ct);

        var duration = TimeSpan.FromMinutes(service.DurationMinutes);
        var interval = TimeSpan.FromMinutes(_options.SlotIntervalMinutes);
        var now = clock.LocalNow;

        var all = SlotCalculator.GetAvailableSlots(date, hours, duration, interval, [], now);
        var free = SlotCalculator.GetAvailableSlots(date, hours, duration, interval, existing, now);

        return (all, free);
    }

    private async Task<Booking> FindForCustomerAsync(string reference, string email, CancellationToken ct)
    {
        var booking = await db.Bookings.Include(b => b.Service)
            .FirstOrDefaultAsync(b => b.Reference == reference, ct);

        // Same response for "no such booking" and "wrong email", so references can't be probed.
        if (booking is null || !string.Equals(booking.CustomerEmail, email.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            throw new NotFoundException($"Booking {reference} was not found.");
        }

        return booking;
    }

    private async Task<BookingDto> CancelAsync(Booking booking, CancellationToken ct)
    {
        if (booking.Status == BookingStatus.Cancelled)
        {
            return booking.ToDto(booking.Service!.Name); // cancelling twice is harmless
        }

        if (booking.Start <= clock.LocalNow)
        {
            throw new BookingRuleException("Bookings that have already started can't be cancelled.");
        }

        booking.Cancel(clock.UtcNow);
        await db.SaveChangesAsync(ct);

        logger.LogInformation("Booking {Reference} cancelled", booking.Reference);

        await TrySendEmailAsync(
            booking.CustomerEmail,
            $"Booking cancelled: {booking.Reference}",
            $"Hi {booking.CustomerName},\n\nYour booking on {booking.Start:dddd d MMMM yyyy 'at' HH:mm} has been cancelled.\n\n{_options.Name}",
            ct);

        return booking.ToDto(booking.Service!.Name);
    }

    // The booking is already saved, so an email failure is logged rather than failing the request.
    private async Task TrySendEmailAsync(string to, string subject, string body, CancellationToken ct)
    {
        try
        {
            await emailSender.SendAsync(to, subject, body, ct);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to send email to {To}", to);
        }
    }
}
