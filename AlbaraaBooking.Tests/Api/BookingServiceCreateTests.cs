using AlbaraaBooking.API.Bookings;
using AlbaraaBooking.Infrastructure.Persistence;
using AlbaraaBooking.Tests.Support;

namespace AlbaraaBooking.Tests.Api;

public class BookingServiceCreateTests
{
    private static DateTime At(int hour) => new(2026, 7, 1, hour, 0, 0, DateTimeKind.Utc);

    private static CreateBookingRequest Request(string resourceId, int startHour, int endHour) => new()
    {
        ResourceId = resourceId,
        UserId = "alice",
        StartDateTime = At(startHour),
        EndDateTime = At(endHour)
    };

    [Fact]
    public async Task Creates_a_booking_when_the_slot_is_free()
    {
        using var db = new SqliteTestDatabase();
        var service = new BookingService(new EfBookingRepository(db.CreateContext()));

        var outcome = await service.CreateAsync(Request("room-1", 9, 10));

        Assert.Equal(CreateStatus.Created, outcome.Status);
        Assert.NotNull(outcome.Booking);
    }

    [Fact]
    public async Task Rejects_an_overlapping_booking_with_conflict()
    {
        using var db = new SqliteTestDatabase();
        var service = new BookingService(new EfBookingRepository(db.CreateContext()));

        await service.CreateAsync(Request("room-1", 9, 11));
        var outcome = await service.CreateAsync(Request("room-1", 10, 12));

        Assert.Equal(CreateStatus.Conflict, outcome.Status);
    }

    [Fact]
    public async Task Allows_back_to_back_bookings()
    {
        using var db = new SqliteTestDatabase();
        var service = new BookingService(new EfBookingRepository(db.CreateContext()));

        await service.CreateAsync(Request("room-1", 9, 10));
        var outcome = await service.CreateAsync(Request("room-1", 10, 11));

        Assert.Equal(CreateStatus.Created, outcome.Status);
    }

    [Fact]
    public async Task Allows_same_slot_on_a_different_resource()
    {
        using var db = new SqliteTestDatabase();
        var service = new BookingService(new EfBookingRepository(db.CreateContext()));

        await service.CreateAsync(Request("room-1", 9, 10));
        var outcome = await service.CreateAsync(Request("room-2", 9, 10));

        Assert.Equal(CreateStatus.Created, outcome.Status);
    }

    [Fact]
    public async Task Rejects_an_inverted_window_as_invalid()
    {
        using var db = new SqliteTestDatabase();
        var service = new BookingService(new EfBookingRepository(db.CreateContext()));

        var outcome = await service.CreateAsync(Request("room-1", 11, 10));

        Assert.Equal(CreateStatus.Invalid, outcome.Status);
    }
}
