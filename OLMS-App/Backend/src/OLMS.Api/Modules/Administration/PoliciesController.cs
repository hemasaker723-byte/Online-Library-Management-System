using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace OLMS.Api.Modules.Administration;

[ApiController]
[Route("api/policies")]
public sealed class PoliciesController : ControllerBase
{
    private readonly IAdministrationService _adminService;

    public PoliciesController(IAdministrationService adminService)
    {
        _adminService = adminService;
    }

    [HttpGet]
    [Authorize]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        var policies = await _adminService.GetPoliciesAsync(ct);
        return Ok(policies);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "librarian")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdatePolicyRequest request, CancellationToken ct)
    {
        var result = await _adminService.UpdatePolicyAsync(id, request, ct);
        if (!result.Ok)
            return StatusCode(result.StatusCode, new { ok = false, reason = result.Reason });

        return Ok(new { ok = true, data = result.Data, message = result.Message });
    }
}
