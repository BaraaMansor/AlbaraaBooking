using AlbaraaBooking.Domain.Bookings;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace AlbaraaBooking.Infrastructure.Persistence;

public class BookingConfiguration : IEntityTypeConfiguration<Booking>
{
    public void Configure(EntityTypeBuilder<Booking> builder)
    {
        builder.ToTable("Bookings");

        builder.HasKey(b => b.Id);

        builder.Property(b => b.ResourceId)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(b => b.UserId)
            .IsRequired()
            .HasMaxLength(200);

        // SQLite hands DateTime back as Unspecified, so force it back to UTC on read.
        var utc = new ValueConverter<DateTime, DateTime>(
            v => v,
            v => DateTime.SpecifyKind(v, DateTimeKind.Utc));

        var nullableUtc = new ValueConverter<DateTime?, DateTime?>(
            v => v,
            v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : v);

        builder.Property(b => b.StartDateTime).HasConversion(utc);
        builder.Property(b => b.EndDateTime).HasConversion(utc);
        builder.Property(b => b.CreatedAt).HasConversion(utc);
        builder.Property(b => b.CancelledAt).HasConversion(nullableUtc);

        builder.Property(b => b.Status)
            .HasConversion<string>()
            .HasMaxLength(20);

        // Optimistic concurrency: EF adds Version to the WHERE clause on updates,
        // so a stale update affects 0 rows and throws DbUpdateConcurrencyException.
        builder.Property(b => b.Version).IsConcurrencyToken();

        // The hot query is "active bookings on a resource in a time range".
        builder.HasIndex(b => new { b.ResourceId, b.StartDateTime });
    }
}
