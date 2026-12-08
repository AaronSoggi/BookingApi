using BookingApi.Domain;
using Microsoft.EntityFrameworkCore;

namespace BookingApi.Data;

/// <summary>Demo data so the API is usable straight after the database is created.</summary>
internal static class SeedData
{
    public static void Apply(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Service>().HasData(
            new Service { Id = 1, Name = "Consultation", Description = "A short introductory chat.", DurationMinutes = 15, Price = 0m },
            new Service { Id = 2, Name = "Standard appointment", Description = "Our most popular option.", DurationMinutes = 30, Price = 25m },
            new Service { Id = 3, Name = "Extended appointment", Description = "For when you need a bit more time.", DurationMinutes = 60, Price = 45m });

        var weekday = (int id, DayOfWeek day) => new OpeningHours
        {
            Id = id,
            DayOfWeek = day,
            OpensAt = new TimeOnly(9, 0),
            ClosesAt = new TimeOnly(17, 0)
        };

        modelBuilder.Entity<OpeningHours>().HasData(
            weekday(1, DayOfWeek.Monday),
            weekday(2, DayOfWeek.Tuesday),
            weekday(3, DayOfWeek.Wednesday),
            weekday(4, DayOfWeek.Thursday),
            weekday(5, DayOfWeek.Friday),
            new OpeningHours { Id = 6, DayOfWeek = DayOfWeek.Saturday, OpensAt = new TimeOnly(10, 0), ClosesAt = new TimeOnly(14, 0) });
    }
}
