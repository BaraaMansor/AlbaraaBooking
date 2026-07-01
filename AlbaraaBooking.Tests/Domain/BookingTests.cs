using AlbaraaBooking.Domain.Bookings;

namespace AlbaraaBooking.Tests.Domain;

public class BookingTests
{
    private static readonly DateTime Start = new(2026, 7, 1, 9, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime End = new(2026, 7, 1, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Now = new(2026, 7, 1, 8, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Create_produces_an_active_booking()
    {
        var booking = Booking.Create("room-1", "alice", Start, End, Now);

        Assert.NotEqual(Guid.Empty, booking.Id);
        Assert.Equal("room-1", booking.ResourceId);
        Assert.Equal("alice", booking.UserId);
        Assert.Equal(BookingStatus.Active, booking.Status);
        Assert.True(booking.IsActive);
    }

    [Fact]
    public void Create_stores_times_as_utc()
    {
        var booking = Booking.Create("room-1", "alice", Start, End, Now);

        Assert.Equal(DateTimeKind.Utc, booking.StartDateTime.Kind);
        Assert.Equal(DateTimeKind.Utc, booking.EndDateTime.Kind);
    }

    [Fact]
    public void Create_rejects_end_before_start()
    {
        Assert.Throws<ArgumentException>(
            () => Booking.Create("room-1", "alice", End, Start, Now));
    }

    [Fact]
    public void Create_rejects_zero_length_window()
    {
        Assert.Throws<ArgumentException>(
            () => Booking.Create("room-1", "alice", Start, Start, Now));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_rejects_missing_resource(string resourceId)
    {
        Assert.Throws<ArgumentException>(
            () => Booking.Create(resourceId, "alice", Start, End, Now));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_rejects_missing_user(string userId)
    {
        Assert.Throws<ArgumentException>(
            () => Booking.Create("room-1", userId, Start, End, Now));
    }
}
