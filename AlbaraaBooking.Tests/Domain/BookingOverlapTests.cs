using AlbaraaBooking.Domain.Bookings;

namespace AlbaraaBooking.Tests.Domain;

public class BookingOverlapTests
{
    // A fixed reference day so the cases read clearly.
    private static DateTime At(int hour) => new(2026, 7, 1, hour, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Identical_windows_overlap()
    {
        Assert.True(BookingOverlap.Overlaps(At(9), At(10), At(9), At(10)));
    }

    [Fact]
    public void Partial_overlap_is_detected()
    {
        // 9-11 vs 10-12 share the 10-11 hour.
        Assert.True(BookingOverlap.Overlaps(At(9), At(11), At(10), At(12)));
    }

    [Fact]
    public void Fully_contained_window_overlaps()
    {
        // 10-11 sits entirely inside 9-12.
        Assert.True(BookingOverlap.Overlaps(At(9), At(12), At(10), At(11)));
    }

    [Fact]
    public void Back_to_back_bookings_do_not_overlap()
    {
        // The key boundary case: 9-10 and 10-11 only touch at 10:00.
        Assert.False(BookingOverlap.Overlaps(At(9), At(10), At(10), At(11)));
    }

    [Fact]
    public void Disjoint_windows_do_not_overlap()
    {
        Assert.False(BookingOverlap.Overlaps(At(9), At(10), At(14), At(15)));
    }

    [Fact]
    public void Overlap_is_symmetric()
    {
        var forward = BookingOverlap.Overlaps(At(9), At(11), At(10), At(12));
        var backward = BookingOverlap.Overlaps(At(10), At(12), At(9), At(11));
        Assert.Equal(forward, backward);
    }

    [Fact]
    public void Active_existing_booking_blocks_an_overlapping_window()
    {
        var existing = Booking.Create("room-1", "alice", At(9), At(11), At(8));

        Assert.True(BookingOverlap.OverlapsExisting(existing, At(10), At(12)));
        Assert.False(BookingOverlap.OverlapsExisting(existing, At(11), At(12)));
    }
}
