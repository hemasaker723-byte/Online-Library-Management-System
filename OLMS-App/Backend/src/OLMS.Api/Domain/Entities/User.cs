using OLMS.Api.Domain.Enums;

namespace OLMS.Api.Domain.Entities;

public class User
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string UniversityId { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public UserRole Role { get; set; }
    public Guid? MembershipTypeId { get; set; }
    public DateOnly CreatedDate { get; set; }

    public MembershipType? MembershipType { get; set; }
    public ICollection<Loan> Loans { get; set; } = new List<Loan>();
    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
    public ICollection<Fine> Fines { get; set; } = new List<Fine>();
    public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
}
