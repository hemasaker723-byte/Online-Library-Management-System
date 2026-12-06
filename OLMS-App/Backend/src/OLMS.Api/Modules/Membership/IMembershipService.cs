using OLMS.Api.Common.Models;

namespace OLMS.Api.Modules.Membership;

public interface IMembershipService
{
    Task<ServiceResult<AuthResponseDto>> RegisterAsync(RegisterRequest request, CancellationToken ct = default);
    Task<ServiceResult<AuthResponseDto>> LoginAsync(LoginRequest request, CancellationToken ct = default);
    Task<UserDto?> GetUserByIdAsync(Guid userId, CancellationToken ct = default);
    Task<IReadOnlyList<UserDto>> GetAllMembersAsync(CancellationToken ct = default);
    Task<ServiceResult<UserDto>> UpdateMemberMembershipTypeAsync(Guid memberId, Guid membershipTypeId, CancellationToken ct = default);
}
