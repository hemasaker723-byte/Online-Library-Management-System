using OLMS.Api.Common.Models;

namespace OLMS.Api.Modules.Fines;

public interface IFineService
{
    Task<DailyJobSummaryDto> RunDailyOverdueJobAsync(DateOnly? runDateOverride = null, CancellationToken ct = default);
    Task<IReadOnlyList<FineDto>> GetMemberFinesAsync(Guid memberId, CancellationToken ct = default);
    Task<IReadOnlyList<FineDto>> GetUnpaidFinesAsync(Guid? memberId = null, CancellationToken ct = default);
    Task<ServiceResult<FineDto>> RecordPaymentAsync(Guid fineId, DateOnly? todayOverride = null, CancellationToken ct = default);
}
