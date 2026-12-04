using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace OLMS.Api.Modules.Administration;

[ApiController]
[Route("api/valid-ids")]
[Authorize(Roles = "librarian")]
public sealed class ValidIdsController : ControllerBase
{
    private readonly IAdministrationService _adminService;

    public ValidIdsController(IAdministrationService adminService)
    {
        _adminService = adminService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        var items = await _adminService.GetValidIdsAsync(ct);
        return Ok(items);
    }

    [HttpPost]
    public async Task<IActionResult> AddOne([FromBody] AddValidIdRequest request, CancellationToken ct)
    {
        var result = await _adminService.AddValidIdsAsync(new[] { request }, ct);
        if (!result.Ok)
            return StatusCode(result.StatusCode, new { ok = false, reason = result.Reason });

        return StatusCode(result.StatusCode, new { ok = true, data = result.Data, message = result.Message });
    }

    [HttpPost("bulk")]
    public async Task<IActionResult> AddBulk([FromBody] BulkAddValidIdsRequest request, CancellationToken ct)
    {
        var result = await _adminService.AddValidIdsAsync(request.Items, ct);
        if (!result.Ok)
            return StatusCode(result.StatusCode, new { ok = false, reason = result.Reason });

        return StatusCode(result.StatusCode, new { ok = true, data = result.Data, message = result.Message });
    }

    [HttpDelete("{universityId}")]
    public async Task<IActionResult> Remove(string universityId, CancellationToken ct)
    {
        var result = await _adminService.RemoveValidIdAsync(universityId, ct);
        if (!result.Ok)
            return StatusCode(result.StatusCode, new { ok = false, reason = result.Reason });

        return Ok(new { ok = true, message = result.Message });
    }
}
