using System.ComponentModel.DataAnnotations;

namespace OLMS.Api.Modules.Administration;

public sealed record MembershipTypeDto(
    Guid Id,
    string Name,
    int BorrowingLimit,
    int LoanPeriodDays,
    decimal FineRatePerDay,
    bool IsDefault
);

public sealed class UpdatePolicyRequest
{
    [Range(1, 50)]
    public int BorrowingLimit { get; set; }

    [Range(1, 365)]
    public int LoanPeriodDays { get; set; }

    [Range(typeof(decimal), "0.00", "1000.00")]
    public decimal FineRatePerDay { get; set; }
}

public sealed record ValidUniversityIdDto(
    string UniversityId,
    string StudentName,
    bool Registered
);

public sealed class AddValidIdRequest
{
    [Required, StringLength(50, MinimumLength = 3)]
    public string UniversityId { get; set; } = string.Empty;

    [Required, StringLength(150, MinimumLength = 2)]
    public string StudentName { get; set; } = string.Empty;
}

public sealed class BulkAddValidIdsRequest
{
    [Required, MinLength(1)]
    public List<AddValidIdRequest> Items { get; set; } = new();
}
