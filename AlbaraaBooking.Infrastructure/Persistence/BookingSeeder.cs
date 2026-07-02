using AlbaraaBooking.Domain.Bookings;

namespace AlbaraaBooking.Infrastructure.Persistence;

/// <summary>
/// Seeds a few sample bookings for local development so the app is not empty on
/// first run. Does nothing if the database already has data.
/// </summary>
public static class BookingSeeder
{
    public static void SeedDevData(BookingDbContext db)
    {
        if (db.Bookings.Any())
            return;

        var now = DateTime.UtcNow;
        var today = now.Date;

        db.Bookings.Add(Booking.Create("room-1", "alice", today.AddHours(9), today.AddHours(10), now));
        db.Bookings.Add(Booking.Create("room-1", "bob", today.AddHours(11), today.AddHours(12), now));
        db.Bookings.Add(Booking.Create("projector", "carol",
            today.AddDays(1).AddHours(14), today.AddDays(1).AddHours(15), now));

        db.SaveChanges();
    }
}
