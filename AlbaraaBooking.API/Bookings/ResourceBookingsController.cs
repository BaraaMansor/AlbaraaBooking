using Microsoft.AspNetCore.Mvc;

namespace AlbaraaBooking.API.Bookings;

[ApiController]
[Route("api/resources/{resourceId}/bookings")]
public class ResourceBookingsController : ControllerBase
{
    private readonly BookingService _service;

    public ResourceBookingsController(BookingService service)
    {
        _service = service;
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<BookingResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetForResource(
        string resourceId,
        [FromQuery] GetBookingsQuery query,
        CancellationToken cancellationToken)
    {
        var page = await _service.GetForResourceAsync(resourceId, query, cancellationToken);

        var response = new PagedResponse<BookingResponse>(
            page.Items.Select(BookingResponse.From).ToList(),
            page.TotalCount,
            page.Page,
            page.PageSize);

        return Ok(response);
    }
}
