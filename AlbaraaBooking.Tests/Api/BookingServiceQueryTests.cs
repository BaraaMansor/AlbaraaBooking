using AlbaraaBooking.API.Bookings;
using AlbaraaBooking.Infrastructure.Persistence;
using AlbaraaBooking.Tests.Support;

namespace AlbaraaBooking.Tests.Api;

public class BookingServiceQueryTests
{
    private static DateTime At(int day, int hour) => new(2026, 7, day, hour, 0, 0, DateTimeKind.Utc);

    private static async Task Seed(BookingService service, string resourceId, int day, int startHour, int endHour)
    {
        var outcome = await service.CreateAsync(new CreateBookingRequest
        {
            ResourceId = resourceId,
            UserId = "alice",
            StartDateTime = At(day, startHour),
            EndDateTime = At(day, endHour)
        });
        Assert.Equal(CreateStatus.Created, outcome.Status);
    }

    [Fact]
    public async Task Returns_only_the_requested_resource()
    {
        using var db = new SqliteTestDatabase();
        var service = new BookingService(new EfBookingRepository(db.CreateContext()));
        await Seed(service, "room-1", 1, 9, 10);
        await Seed(service, "room-2", 1, 9, 10);

        var page = await service.GetForResourceAsync("room-1", new GetBookingsQuery());

        Assert.Single(page.Items);
        Assert.Equal("room-1", page.Items[0].ResourceId);
    }

    [Fact]
    public async Task Filters_by_date_window()
    {
        using var db = new SqliteTestDatabase();
        var service = new BookingService(new EfBookingRepository(db.CreateContext()));
        await Seed(service, "room-1", 1, 9, 10);
        await Seed(service, "room-1", 3, 9, 10);

        var page = await service.GetForResourceAsync("room-1", new GetBookingsQuery
        {
            From = At(2, 0),
            To = At(4, 0)
        });

        Assert.Single(page.Items);
        Assert.Equal(At(3, 9), page.Items[0].StartDateTime);
    }

    [Fact]
    public async Task Sorts_by_start_ascending_by_default()
    {
        using var db = new SqliteTestDatabase();
        var service = new BookingService(new EfBookingRepository(db.CreateContext()));
        await Seed(service, "room-1", 1, 14, 15);
        await Seed(service, "room-1", 1, 9, 10);

        var page = await service.GetForResourceAsync("room-1", new GetBookingsQuery());

        Assert.Equal(At(1, 9), page.Items[0].StartDateTime);
        Assert.Equal(At(1, 14), page.Items[1].StartDateTime);
    }

    [Fact]
    public async Task Paginates_and_reports_total()
    {
        using var db = new SqliteTestDatabase();
        var service = new BookingService(new EfBookingRepository(db.CreateContext()));
        await Seed(service, "room-1", 1, 9, 10);
        await Seed(service, "room-1", 1, 10, 11);
        await Seed(service, "room-1", 1, 11, 12);

        var page = await service.GetForResourceAsync("room-1", new GetBookingsQuery
        {
            Page = 1,
            PageSize = 2
        });

        Assert.Equal(2, page.Items.Count);
        Assert.Equal(3, page.TotalCount);
    }
}
