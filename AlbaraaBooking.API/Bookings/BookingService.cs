using AlbaraaBooking.Domain.Bookings;

namespace AlbaraaBooking.API.Bookings;

/// <summary>
/// The outcome of a create attempt, so the controller can pick the right status code
/// without throwing for the expected "slot is taken" case.
/// </summary>
public enum CreateStatus
{
    Created,
    Invalid,
    Conflict
}

public record CreateBookingOutcome(CreateStatus Status, Booking? Booking, string? Error)
{
    public static CreateBookingOutcome Created(Booking booking) => new(CreateStatus.Created, booking, null);
    public static CreateBookingOutcome Invalid(string error) => new(CreateStatus.Invalid, null, error);
    public static CreateBookingOutcome Conflict(string error) => new(CreateStatus.Conflict, null, error);
}

/// <summary>
/// Orchestrates booking use-cases on top of the repository. Keeps the controller thin.
/// </summary>
public class BookingService
{
    private readonly IBookingRepository _repository;

    public BookingService(IBookingRepository repository)
    {
        _repository = repository;
    }

    public async Task<CreateBookingOutcome> CreateAsync(
        CreateBookingRequest request,
        CancellationToken cancellationToken = default)
    {
        Booking booking;
        try
        {
            booking = Booking.Create(
                request.ResourceId,
                request.UserId,
                request.StartDateTime,
                request.EndDateTime,
                DateTime.UtcNow);
        }
        catch (ArgumentException ex)
        {
            return CreateBookingOutcome.Invalid(ex.Message);
        }

        var overlapping = await _repository.GetActiveOverlappingAsync(
            booking.ResourceId,
            booking.StartDateTime,
            booking.EndDateTime,
            cancellationToken);

        if (overlapping.Count > 0)
            return CreateBookingOutcome.Conflict("The resource is already booked for part of that window.");

        await _repository.AddAsync(booking, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        return CreateBookingOutcome.Created(booking);
    }

    public Task<Booking?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return _repository.GetByIdAsync(id, cancellationToken);
    }
}
