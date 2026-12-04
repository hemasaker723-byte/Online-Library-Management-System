namespace OLMS.Api.Modules.Fines;

public sealed record FineDto(
    Guid Id,
    Guid LoanId,
    Guid BookId,
    string BookTitle,
    Guid MemberId,
    string MemberName,
    string MemberUniversityId,
    int OverdueDays,
    decimal Amount,
    string Status,
    string? PaymentDate
);

public sealed record DailyJobSummaryDto(
    string RunDate,
    int OverdueLoansChecked,
    int FinesCreated,
    int FinesUpdated
);
