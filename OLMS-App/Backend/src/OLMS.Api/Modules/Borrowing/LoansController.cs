using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OLMS.Api.Common.Security;

namespace OLMS.Api.Modules.Borrowing;

[ApiController]
[Route("api/loans")]
[Authorize]
public sealed class LoansController : ControllerBase
{
    private readonly IBorrowingService _borrowingService;

    public LoansController(IBorrowingService borrowingService)
    {
        _borrowingService = borrowingService;
    }

    [HttpGet("my")]
    [Authorize(Roles = "member")]
    public async Task<IActionResult> GetMyLoans(CancellationToken ct)
    {
        var loans = await _borrowingService.GetMemberLoansAsync(User.GetUserId(), ct: ct);
        return Ok(loans);
    }

    [HttpGet("active")]
    [Authorize(Roles = "librarian")]
    public async Task<IActionResult> GetActiveLoans(CancellationToken ct)
    {
        var loans = await _borrowingService.GetActiveLoansAsync(ct: ct);
        return Ok(loans);
    }

    [HttpPost("issue")]
    [Authorize(Roles = "librarian")]
    public async Task<IActionResult> Issue([FromBody] IssueBookRequest request, CancellationToken ct)
    {
        var result = await _borrowingService.IssueBookAsync(request, ct: ct);
        if (!result.Ok)
            return StatusCode(result.StatusCode, new { ok = false, reason = result.Reason });

        return StatusCode(result.StatusCode, new { ok = true, data = result.Data, message = result.Message });
    }

    [HttpPost("borrow")]
    [Authorize(Roles = "member")]
    public async Task<IActionResult> Borrow([FromBody] BorrowBookRequest request, CancellationToken ct)
    {
        var result = await _borrowingService.IssueBookAsync(
            new IssueBookRequest { BookId = request.BookId, MemberId = User.GetUserId() },
            ct: ct);
        if (!result.Ok)
            return StatusCode(result.StatusCode, new { ok = false, reason = result.Reason });

        return StatusCode(result.StatusCode, new { ok = true, data = result.Data, message = result.Message });
    }

    [HttpPost("{id:guid}/return")]
    [Authorize(Roles = "librarian")]
    public async Task<IActionResult> Return(Guid id, CancellationToken ct)
    {
        var result = await _borrowingService.ReturnBookAsync(id, ct: ct);
        if (!result.Ok)
            return StatusCode(result.StatusCode, new { ok = false, reason = result.Reason });

        return Ok(new { ok = true, data = result.Data, message = result.Message });
    }

    [HttpPost("{id:guid}/renew")]
    [Authorize(Roles = "member")]
    public async Task<IActionResult> Renew(Guid id, CancellationToken ct)
    {
        var result = await _borrowingService.RenewLoanAsync(id, User.GetUserId(), ct: ct);
        if (!result.Ok)
            return StatusCode(result.StatusCode, new { ok = false, reason = result.Reason });

        return Ok(new { ok = true, data = result.Data, message = result.Message });
    }
}
