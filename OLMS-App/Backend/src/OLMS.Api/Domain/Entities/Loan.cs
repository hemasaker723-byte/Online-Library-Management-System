using OLMS.Api.Domain.Enums;

namespace OLMS.Api.Domain.Entities;

public class Loan
{
    public Guid Id { get; set; }
    public Guid BookId { get; set; }
    public Guid MemberId { get; set; }
    public DateOnly IssueDate { get; set; }
    public DateOnly DueDate { get; set; }
    public DateOnly? ReturnDate { get; set; }
    public LoanStatus Status { get; set; } = LoanStatus.OnTime;

    public Book Book { get; set; } = null!;
    public User Member { get; set; } = null!;
    public Fine? Fine { get; set; }
}
