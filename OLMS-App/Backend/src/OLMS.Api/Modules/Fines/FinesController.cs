using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OLMS.Api.Common.Security;

namespace OLMS.Api.Modules.Fines;

[ApiController]
[Route("api/fines")]
[Authorize]
public sealed class FinesController : ControllerBase
{
    private readonly IFineService _fineService;

    public FinesController(IFineService fineService)
    {
        _fineService = fineService;
    }

    [HttpGet("my")]
    [Authorize(Roles = "member")]
    public async Task<IActionResult> GetMyFines(CancellationToken ct)
    {
        var fines = await _fineService.GetMemberFinesAsync(User.GetUserId(), ct);
        return Ok(fines);
    }

    [HttpGet("unpaid")]
    [Authorize(Roles = "librarian")]
    public async Task<IActionResult> GetUnpaid([FromQuery] Guid? memberId, CancellationToken ct)
    {
        var fines = await _fineService.GetUnpaidFinesAsync(memberId, ct);
        return Ok(fines);
    }

    [HttpPost("{id:guid}/pay")]
    [Authorize(Roles = "librarian")]
    public async Task<IActionResult> RecordPayment(Guid id, CancellationToken ct)
    {
        var result = await _fineService.RecordPaymentAsync(id, ct: ct);
        if (!result.Ok)
            return StatusCode(result.StatusCode, new { ok = false, reason = result.Reason });

        return Ok(new { ok = true, data = result.Data, message = result.Message });
    }

    [HttpPost("run-daily-job")]
    [Authorize(Roles = "librarian")]
    public async Task<IActionResult> RunDailyJob(CancellationToken ct)
    {
        var summary = await _fineService.RunDailyOverdueJobAsync(ct: ct);
        return Ok(new { ok = true, data = summary, message = "Overdue fine calculation completed." });
    }
}
