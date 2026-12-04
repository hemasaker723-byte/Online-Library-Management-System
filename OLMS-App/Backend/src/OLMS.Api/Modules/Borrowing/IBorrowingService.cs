using OLMS.Api.Common.Models;

namespace OLMS.Api.Modules.Borrowing;

public interface IBorrowingService
{
    Task<ServiceResult<LoanDto>> IssueBookAsync(IssueBookRequest request, DateOnly? todayOverride = null, CancellationToken ct = default);
    Task<ServiceResult<LoanDto>> ReturnBookAsync(Guid loanId, DateOnly? todayOverride = null, CancellationToken ct = default);
    Task<ServiceResult<LoanDto>> RenewLoanAsync(Guid loanId, Guid memberId, DateOnly? todayOverride = null, CancellationToken ct = default);
    Task<IReadOnlyList<LoanDto>> GetMemberLoansAsync(Guid memberId, DateOnly? todayOverride = null, CancellationToken ct = default);
    Task<IReadOnlyList<LoanDto>> GetActiveLoansAsync(DateOnly? todayOverride = null, CancellationToken ct = default);
}
