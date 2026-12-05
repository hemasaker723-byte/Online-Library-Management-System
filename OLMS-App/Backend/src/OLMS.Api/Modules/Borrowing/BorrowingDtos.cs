using System.ComponentModel.DataAnnotations;

namespace OLMS.Api.Modules.Borrowing;

public sealed record LoanDto(
    Guid Id,
    Guid BookId,
    string BookTitle,
    Guid MemberId,
    string MemberName,
    string MemberUniversityId,
    string IssueDate,
    string DueDate,
    string? ReturnDate,
    string Status
);

public sealed class IssueBookRequest
{
    [Required]
    public Guid BookId { get; set; }

    [Required]
    public Guid MemberId { get; set; }
}

public sealed class BorrowBookRequest
{
    [Required]
    public Guid BookId { get; set; }
}
