using System.ComponentModel.DataAnnotations;

namespace OLMS.Api.Modules.Membership;

public sealed record UserDto(
    Guid Id,
    string Name,
    string UniversityId,
    string Role,
    Guid? MembershipTypeId,
    string? MembershipTypeName,
    string CreatedDate
);

public sealed record AuthResponseDto(
    string Token,
    UserDto User
);

public sealed class RegisterRequest
{
    [Required, StringLength(150, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(50, MinimumLength = 3)]
    public string UniversityId { get; set; } = string.Empty;

    [Required, StringLength(128, MinimumLength = 6)]
    public string Password { get; set; } = string.Empty;
}

public sealed class LoginRequest
{
    [Required, StringLength(50, MinimumLength = 1)]
    public string UniversityId { get; set; } = string.Empty;

    [Required, StringLength(128, MinimumLength = 1)]
    public string Password { get; set; } = string.Empty;
}

public sealed class UpdateMemberMembershipRequest
{
    [Required]
    public Guid MembershipTypeId { get; set; }
}
