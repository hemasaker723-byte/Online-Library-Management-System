using System.Collections.Concurrent;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using OLMS.Api.Domain.Entities;

namespace OLMS.Api.Common.Security;

public interface IJwtTokenService
{
    string GenerateToken(User user);
    string? RefreshToken(ClaimsPrincipal principal);
    void RevokeToken(string jti, DateTime expiresUtc);
    bool IsRevoked(string jti);
}

public sealed class JwtTokenService : IJwtTokenService
{
    private readonly IConfiguration _config;
    private readonly ConcurrentDictionary<string, DateTime> _revokedJtis = new();

    public JwtTokenService(IConfiguration config)
    {
        _config = config;
    }

    public string GenerateToken(User user)
    {
        var roleString = user.Role.ToString().ToLowerInvariant(); // "member" | "librarian"
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Name),
            new(ClaimTypes.Role, roleString),
            new("universityId", user.UniversityId)
        };

        return CreateSignedToken(claims);
    }

    public string? RefreshToken(ClaimsPrincipal principal)
    {
        var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        var name = principal.FindFirstValue(ClaimTypes.Name);
        var role = principal.FindFirstValue(ClaimTypes.Role);
        var universityId = principal.FindFirstValue("universityId");

        if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(role) || string.IsNullOrWhiteSpace(universityId))
            return null;

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, userId),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
            new(ClaimTypes.NameIdentifier, userId),
            new(ClaimTypes.Name, name ?? string.Empty),
            new(ClaimTypes.Role, role),
            new("universityId", universityId)
        };

        return CreateSignedToken(claims);
    }

    public void RevokeToken(string jti, DateTime expiresUtc)
    {
        CleanupExpired();
        _revokedJtis[jti] = expiresUtc;
    }

    public bool IsRevoked(string jti)
    {
        CleanupExpired();
        return _revokedJtis.ContainsKey(jti);
    }

    private string CreateSignedToken(IEnumerable<Claim> claims)
    {
        var key = _config["Jwt:Key"];
        if (string.IsNullOrWhiteSpace(key) || key.Length < 32)
            throw new InvalidOperationException("Jwt:Key must be configured with at least 32 characters.");

        var timeoutMinutes = _config.GetValue<int?>("Jwt:InactivityTimeoutMinutes") ?? 30;
        var issuer = _config["Jwt:Issuer"] ?? "NorthgateOLMS";
        var audience = _config["Jwt:Audience"] ?? "NorthgateOLMS.Client";

        var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
        var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: DateTime.UtcNow.AddMinutes(timeoutMinutes),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private void CleanupExpired()
    {
        var now = DateTime.UtcNow;
        foreach (var entry in _revokedJtis)
        {
            if (entry.Value <= now)
                _revokedJtis.TryRemove(entry.Key, out _);
        }
    }
}
