using BookingApi.Domain;
using Microsoft.EntityFrameworkCore;

namespace BookingApi.Data;

public class BookingDbContext(DbContextOptions<BookingDbContext> options) : DbContext(options)
{
    public DbSet<Service> Services => Set<Service>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<OpeningHours> OpeningHours => Set<OpeningHours>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Service>(entity =>
        {
            entity.Property(s => s.Name).HasMaxLength(100);
            entity.Property(s => s.Description).HasMaxLength(500);
            entity.Property(s => s.Price).HasPrecision(10, 2);
        });

        modelBuilder.Entity<Booking>(entity =>
        {
            entity.Property(b => b.Reference).HasMaxLength(12);
            entity.HasIndex(b => b.Reference).IsUnique();

            entity.Property(b => b.CustomerName).HasMaxLength(100);
            entity.Property(b => b.CustomerEmail).HasMaxLength(254);

            entity.Property(b => b.Status).HasConversion<string>().HasMaxLength(20);

            // Availability queries filter by status and time, so index them together.
            entity.HasIndex(b => new { b.Status, b.Start, b.End });

            entity.HasOne(b => b.Service)
                .WithMany(s => s.Bookings)
                .HasForeignKey(b => b.ServiceId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<OpeningHours>(entity =>
        {
            entity.HasIndex(o => o.DayOfWeek).IsUnique();
        });

        SeedData.Apply(modelBuilder);
    }
}
