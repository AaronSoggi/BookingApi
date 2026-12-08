using System.Threading.RateLimiting;
using BookingApi.Data;
using BookingApi.Options;
using BookingApi.Services;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace BookingApi.Infrastructure;

public static class RateLimitPolicies
{
    public const string Bookings = "bookings";
}

public static class BookingApiServiceCollectionExtensions
{
    public static IServiceCollection AddBookingApi(this IServiceCollection services)
    {
        services.AddOptions<BusinessOptions>()
            .BindConfiguration(BusinessOptions.SectionName)
            .ValidateDataAnnotations()
            .Validate(o => TimeZoneExists(o.TimeZone), "Business:TimeZone is not a recognised time zone.")
            .ValidateOnStart();

        services.AddOptions<AdminOptions>().BindConfiguration(AdminOptions.SectionName);

        // The provider is read when the context is first created, not at startup,
        // so tests (and environments) can swap it through configuration alone.
        services.AddDbContext<BookingDbContext>((sp, options) =>
        {
            var config = sp.GetRequiredService<IConfiguration>();
            var connectionString = config.GetConnectionString("BookingDb")
                ?? throw new InvalidOperationException("Connection string 'BookingDb' is missing.");

            if (IsSqlite(config))
            {
                options.UseSqlite(connectionString);
            }
            else
            {
                options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure());
            }
        });

        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<BusinessClock>();
        services.AddSingleton<IEmailSender, LoggingEmailSender>();
        services.AddScoped<IServiceCatalog, ServiceCatalog>();
        services.AddScoped<IBookingService, BookingService>();

        services.AddExceptionHandler<ProblemDetailsExceptionHandler>();
        services.AddProblemDetails();
        services.AddHealthChecks();

        services.AddRateLimiter(limiter =>
        {
            limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            limiter.AddPolicy(RateLimitPolicies.Bookings, context =>
            {
                var permitLimit = context.RequestServices.GetRequiredService<IConfiguration>()
                    .GetValue("RateLimiting:BookingsPerMinute", 10);

                return RateLimitPartition.GetFixedWindowLimiter(
                    context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = permitLimit,
                        Window = TimeSpan.FromMinutes(1)
                    });
            });
        });

        return services;
    }

    public static bool IsSqlite(IConfiguration config) =>
        string.Equals(config["Database:Provider"], "Sqlite", StringComparison.OrdinalIgnoreCase);

    private static bool TimeZoneExists(string id) =>
        TimeZoneInfo.TryFindSystemTimeZoneById(id, out _);
}
