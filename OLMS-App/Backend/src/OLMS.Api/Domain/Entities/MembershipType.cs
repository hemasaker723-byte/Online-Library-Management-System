namespace OLMS.Api.Domain.Entities;

public class MembershipType
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int BorrowingLimit { get; set; }
    public int LoanPeriodDays { get; set; }
    public decimal FineRatePerDay { get; set; }
    public bool IsDefault { get; set; }

    public ICollection<User> Users { get; set; } = new List<User>();
}
