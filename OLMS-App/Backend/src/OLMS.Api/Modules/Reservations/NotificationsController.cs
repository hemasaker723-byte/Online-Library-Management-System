using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OLMS.Api.Common.Security;

namespace OLMS.Api.Modules.Reservations;

[ApiController]
[Route("api/notifications")]
[Authorize(Roles = "member")]
public sealed class NotificationsController : ControllerBase
{
    private readonly IReservationService _reservationService;

    public NotificationsController(IReservationService reservationService)
    {
        _reservationService = reservationService;
    }

    [HttpGet("my")]
    public async Task<IActionResult> GetMyNotifications(CancellationToken ct)
    {
        var items = await _reservationService.GetMemberNotificationsAsync(User.GetUserId(), ct);
        return Ok(items);
    }

    [HttpPut("{id:guid}/read")]
    public async Task<IActionResult> MarkRead(Guid id, CancellationToken ct)
    {
        var result = await _reservationService.MarkNotificationReadAsync(id, User.GetUserId(), ct);
        if (!result.Ok)
            return StatusCode(result.StatusCode, new { ok = false, reason = result.Reason });

        return Ok(new { ok = true, data = result.Data, message = result.Message });
    }
}
