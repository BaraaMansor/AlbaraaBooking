using AlbaraaBooking.API.Bookings;
using AlbaraaBooking.Domain.Bookings;
using AlbaraaBooking.Infrastructure.Persistence;
using AlbaraaBooking.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace AlbaraaBooking.Tests.Api;

public class BookingConcurrencyTests
{
    private static DateTime At(int hour) => new(2026, 7, 1, hour, 0, 0, DateTimeKind.Utc);

    private static CreateBookingRequest SlotRequest => new()
    {
        ResourceId = "room-1",
        UserId = "alice",
        StartDateTime = At(9),
        EndDateTime = At(10)
    };

    [Fact]
    public async Task Concurrent_cancels_of_the_same_booking_raise_a_concurrency_conflict()
    {
        using var db = new SqliteTestDatabase();
        var service = new BookingService(new EfBookingRepository(db.CreateContext()));
        var created = await service.CreateAsync(SlotRequest);
        var id = created.Booking!.Id;

        // Two independent units of work load the same row before either saves.
        await using var contextA = db.CreateContext();
        await using var contextB = db.CreateContext();
        var a = await contextA.Bookings.SingleAsync(b => b.Id == id);
        var b = await contextB.Bookings.SingleAsync(x => x.Id == id);

        a.Cancel(DateTime.UtcNow);
        await contextA.SaveChangesAsync();

        b.Cancel(DateTime.UtcNow);
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => contextB.SaveChangesAsync());
    }

    [Fact]
    public async Task Two_racing_creates_for_the_same_slot_produce_exactly_one_booking()
    {
        var file = Path.Combine(Path.GetTempPath(), $"albaraa-concurrency-{Guid.NewGuid():N}.db");
        var connectionString = $"Data Source={file}";

        try
        {
            using (var context = NewContext(connectionString))
                context.Database.EnsureCreated();

            // Each caller gets its own context/connection so they genuinely contend.
            await using var contextA = NewContext(connectionString);
            await using var contextB = NewContext(connectionString);
            var callerA = new BookingService(new EfBookingRepository(contextA));
            var callerB = new BookingService(new EfBookingRepository(contextB));

            var results = await Task.WhenAll(
                Task.Run(() => callerA.CreateAsync(SlotRequest)),
                Task.Run(() => callerB.CreateAsync(SlotRequest)));

            var created = results.Count(r => r.Status == CreateStatus.Created);
            var conflicts = results.Count(r => r.Status == CreateStatus.Conflict);
            Assert.Equal(1, created);
            Assert.Equal(1, conflicts);

            // And the database really holds only one booking for that slot.
            using (var verify = NewContext(connectionString))
            {
                var persisted = await verify.Bookings.CountAsync();
                Assert.Equal(1, persisted);
            }
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            if (File.Exists(file))
                File.Delete(file);
        }
    }

    private static BookingDbContext NewContext(string connectionString)
    {
        var options = new DbContextOptionsBuilder<BookingDbContext>()
            .UseSqlite(connectionString)
            .Options;
        return new BookingDbContext(options);
    }
}
