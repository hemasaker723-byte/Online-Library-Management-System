using OLMS.Api.Domain.Enums;

namespace OLMS.Api.Domain.Entities;

public class Fine
{
    public Guid Id { get; set; }
    public Guid LoanId { get; set; }
    public Guid MemberId { get; set; }
    public int OverdueDays { get; set; }
    public decimal Amount { get; set; }
    public FineStatus Status { get; set; } = FineStatus.Unpaid;
    public DateOnly? PaymentDate { get; set; }

    public Loan Loan { get; set; } = null!;
    public User Member { get; set; } = null!;
}
