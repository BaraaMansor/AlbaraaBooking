using AlbaraaBooking.API.Bookings;
using AlbaraaBooking.Domain.Bookings;
using AlbaraaBooking.Infrastructure.Persistence;
using AlbaraaBooking.Tests.Support;

namespace AlbaraaBooking.Tests.Api;

public class BookingServiceCancelTests
{
    private static DateTime At(int hour) => new(2026, 7, 1, hour, 0, 0, DateTimeKind.Utc);

    private static CreateBookingRequest Request(int startHour, int endHour) => new()
    {
        ResourceId = "room-1",
        UserId = "alice",
        StartDateTime = At(startHour),
        EndDateTime = At(endHour)
    };

    [Fact]
    public async Task Cancel_marks_the_booking_cancelled()
    {
        using var db = new SqliteTestDatabase();
        var service = new BookingService(new EfBookingRepository(db.CreateContext()));
        var created = await service.CreateAsync(Request(9, 10));

        var cancelled = await service.CancelAsync(created.Booking!.Id);

        Assert.True(cancelled);
        var reloaded = await service.GetByIdAsync(created.Booking!.Id);
        Assert.Equal(BookingStatus.Cancelled, reloaded!.Status);
        Assert.NotNull(reloaded.CancelledAt);
    }

    [Fact]
    public async Task Cancel_returns_false_for_an_unknown_id()
    {
        using var db = new SqliteTestDatabase();
        var service = new BookingService(new EfBookingRepository(db.CreateContext()));

        var cancelled = await service.CancelAsync(Guid.NewGuid());

        Assert.False(cancelled);
    }

    [Fact]
    public async Task A_cancelled_slot_can_be_rebooked()
    {
        using var db = new SqliteTestDatabase();
        var service = new BookingService(new EfBookingRepository(db.CreateContext()));
        var created = await service.CreateAsync(Request(9, 10));
        await service.CancelAsync(created.Booking!.Id);

        var rebooked = await service.CreateAsync(Request(9, 10));

        Assert.Equal(CreateStatus.Created, rebooked.Status);
    }

    [Fact]
    public async Task Cancelled_bookings_are_hidden_by_default_but_visible_on_request()
    {
        using var db = new SqliteTestDatabase();
        var service = new BookingService(new EfBookingRepository(db.CreateContext()));
        var created = await service.CreateAsync(Request(9, 10));
        await service.CancelAsync(created.Booking!.Id);

        var hidden = await service.GetForResourceAsync("room-1", new GetBookingsQuery());
        var shown = await service.GetForResourceAsync("room-1", new GetBookingsQuery { IncludeCancelled = true });

        Assert.Empty(hidden.Items);
        Assert.Single(shown.Items);
    }

    [Fact]
    public async Task Cancel_is_idempotent()
    {
        using var db = new SqliteTestDatabase();
        var service = new BookingService(new EfBookingRepository(db.CreateContext()));
        var created = await service.CreateAsync(Request(9, 10));

        Assert.True(await service.CancelAsync(created.Booking!.Id));
        Assert.True(await service.CancelAsync(created.Booking!.Id));
    }
}
