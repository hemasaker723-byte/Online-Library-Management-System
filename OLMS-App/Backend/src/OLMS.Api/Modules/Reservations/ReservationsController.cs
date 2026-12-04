using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OLMS.Api.Common.Security;

namespace OLMS.Api.Modules.Reservations;

[ApiController]
[Route("api")]
public sealed class ReservationsController : ControllerBase
{
    private readonly IReservationService _reservationService;

    public ReservationsController(IReservationService reservationService)
    {
        _reservationService = reservationService;
    }

    [HttpPost("reservations")]
    [Authorize(Roles = "member")]
    public async Task<IActionResult> Reserve([FromBody] CreateReservationRequest request, CancellationToken ct)
    {
        var result = await _reservationService.ReserveBookAsync(User.GetUserId(), request.BookId, ct);
        if (!result.Ok)
            return StatusCode(result.StatusCode, new { ok = false, reason = result.Reason });

        return StatusCode(result.StatusCode, new { ok = true, data = result.Data, message = result.Message });
    }

    [HttpGet("reservations/my")]
    [Authorize(Roles = "member")]
    public async Task<IActionResult> GetMyReservations(CancellationToken ct)
    {
        var items = await _reservationService.GetMemberReservationsAsync(User.GetUserId(), ct);
        return Ok(items);
    }

    [HttpGet("books/{bookId:guid}/reservations")]
    [AllowAnonymous]
    public async Task<IActionResult> GetBookQueue(Guid bookId, CancellationToken ct)
    {
        var queue = await _reservationService.GetBookWaitingListAsync(bookId, ct);
        return Ok(queue);
    }
}
