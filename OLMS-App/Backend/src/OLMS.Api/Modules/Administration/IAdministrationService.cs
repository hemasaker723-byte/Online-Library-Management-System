using OLMS.Api.Common.Models;

namespace OLMS.Api.Modules.Administration;

public interface IAdministrationService
{
    Task<IReadOnlyList<MembershipTypeDto>> GetPoliciesAsync(CancellationToken ct = default);
    Task<ServiceResult<MembershipTypeDto>> UpdatePolicyAsync(Guid id, UpdatePolicyRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<ValidUniversityIdDto>> GetValidIdsAsync(CancellationToken ct = default);
    Task<ServiceResult<IReadOnlyList<ValidUniversityIdDto>>> AddValidIdsAsync(IEnumerable<AddValidIdRequest> items, CancellationToken ct = default);
    Task<ServiceResult<bool>> RemoveValidIdAsync(string universityId, CancellationToken ct = default);
}
