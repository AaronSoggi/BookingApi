using BookingApi.Contracts;
using BookingApi.Data;
using BookingApi.Domain;
using BookingApi.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace BookingApi.Services;

public interface IServiceCatalog
{
    Task<IReadOnlyList<ServiceDto>> GetActiveAsync(CancellationToken ct);
    Task<ServiceDto> GetAsync(int id, CancellationToken ct);
    Task<IReadOnlyList<OpeningHoursDto>> GetOpeningHoursAsync(CancellationToken ct);
    Task<ServiceDto> CreateAsync(SaveServiceRequest request, CancellationToken ct);
    Task<ServiceDto> UpdateAsync(int id, SaveServiceRequest request, CancellationToken ct);
    Task DeactivateAsync(int id, CancellationToken ct);
}

public class ServiceCatalog(BookingDbContext db) : IServiceCatalog
{
    public async Task<IReadOnlyList<ServiceDto>> GetActiveAsync(CancellationToken ct) =>
        await db.Services
            .AsNoTracking()
            .Where(s => s.IsActive)
            .OrderBy(s => s.Name)
            .Select(s => new ServiceDto(s.Id, s.Name, s.Description, s.DurationMinutes, s.Price))
            .ToListAsync(ct);

    public async Task<ServiceDto> GetAsync(int id, CancellationToken ct)
    {
        var service = await db.Services.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id && s.IsActive, ct)
            ?? throw new NotFoundException($"Service {id} was not found.");

        return service.ToDto();
    }

    public async Task<IReadOnlyList<OpeningHoursDto>> GetOpeningHoursAsync(CancellationToken ct)
    {
        var hours = await db.OpeningHours.AsNoTracking().ToListAsync(ct);

        // Sort Monday first, which is how UK customers read a week.
        return hours
            .OrderBy(h => ((int)h.DayOfWeek + 6) % 7)
            .Select(h => h.ToDto())
            .ToList();
    }

    public async Task<ServiceDto> CreateAsync(SaveServiceRequest request, CancellationToken ct)
    {
        var service = new Service
        {
            Name = request.Name.Trim(),
            Description = request.Description?.Trim(),
            DurationMinutes = request.DurationMinutes,
            Price = request.Price
        };

        db.Services.Add(service);
        await db.SaveChangesAsync(ct);

        return service.ToDto();
    }

    public async Task<ServiceDto> UpdateAsync(int id, SaveServiceRequest request, CancellationToken ct)
    {
        var service = await FindActiveAsync(id, ct);

        service.Name = request.Name.Trim();
        service.Description = request.Description?.Trim();
        service.DurationMinutes = request.DurationMinutes;
        service.Price = request.Price;

        await db.SaveChangesAsync(ct);

        return service.ToDto();
    }

    public async Task DeactivateAsync(int id, CancellationToken ct)
    {
        var service = await FindActiveAsync(id, ct);

        // Soft delete: existing bookings keep their service, but it can't be booked again.
        service.IsActive = false;
        await db.SaveChangesAsync(ct);
    }

    private async Task<Service> FindActiveAsync(int id, CancellationToken ct) =>
        await db.Services.FirstOrDefaultAsync(s => s.Id == id && s.IsActive, ct)
            ?? throw new NotFoundException($"Service {id} was not found.");
}
