using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OLMS.Api.Common.Security;

namespace OLMS.Api.Modules.Membership;

[ApiController]
[Route("api")]
public sealed class AuthController : ControllerBase
{
    private readonly IMembershipService _membershipService;
    private readonly IJwtTokenService _jwtTokenService;

    public AuthController(IMembershipService membershipService, IJwtTokenService jwtTokenService)
    {
        _membershipService = membershipService;
        _jwtTokenService = jwtTokenService;
    }

    [HttpPost("auth/register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request, CancellationToken ct)
    {
        var result = await _membershipService.RegisterAsync(request, ct);
        if (!result.Ok)
            return StatusCode(result.StatusCode, new { ok = false, reason = result.Reason });

        return StatusCode(result.StatusCode, new { ok = true, data = result.Data, message = result.Message });
    }

    [HttpPost("auth/login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken ct)
    {
        var result = await _membershipService.LoginAsync(request, ct);
        if (!result.Ok)
            return StatusCode(result.StatusCode, new { ok = false, reason = result.Reason });

        return Ok(new { ok = true, data = result.Data, message = result.Message });
    }

    [HttpPost("auth/logout")]
    [Authorize]
    public IActionResult Logout()
    {
        var jti = User.GetJti();
        var expClaim = User.FindFirstValue(JwtRegisteredClaimNames.Exp);
        if (!string.IsNullOrWhiteSpace(jti))
        {
            var expiresUtc = long.TryParse(expClaim, out var seconds)
                ? DateTimeOffset.FromUnixTimeSeconds(seconds).UtcDateTime
                : DateTime.UtcNow.AddMinutes(30);
            _jwtTokenService.RevokeToken(jti, expiresUtc);
        }

        return Ok(new { ok = true, message = "Logged out successfully." });
    }

    [HttpGet("auth/me")]
    [Authorize]
    public async Task<IActionResult> Me(CancellationToken ct)
    {
        var userId = User.GetUserId();
        var user = await _membershipService.GetUserByIdAsync(userId, ct);
        if (user is null)
            return Unauthorized(new { ok = false, reason = "User session is no longer valid." });

        return Ok(user);
    }

    [HttpGet("members")]
    [Authorize(Roles = "librarian")]
    public async Task<IActionResult> GetMembers(CancellationToken ct)
    {
        var members = await _membershipService.GetAllMembersAsync(ct);
        return Ok(members);
    }

    [HttpPut("members/{id:guid}/membership-type")]
    [Authorize(Roles = "librarian")]
    public async Task<IActionResult> UpdateMemberMembershipType(
        Guid id,
        [FromBody] UpdateMemberMembershipRequest request,
        CancellationToken ct)
    {
        var result = await _membershipService.UpdateMemberMembershipTypeAsync(id, request.MembershipTypeId, ct);
        if (!result.Ok)
            return StatusCode(result.StatusCode, new { ok = false, reason = result.Reason });

        return Ok(new { ok = true, data = result.Data, message = result.Message });
    }
}
