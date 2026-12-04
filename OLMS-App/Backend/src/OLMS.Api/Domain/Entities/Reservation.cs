using OLMS.Api.Domain.Enums;

namespace OLMS.Api.Domain.Entities;

public class Reservation
{
    public Guid Id { get; set; }
    public Guid BookId { get; set; }
    public Guid MemberId { get; set; }
    public DateTime CreatedAt { get; set; }
    public ReservationStatus Status { get; set; } = ReservationStatus.Waiting;

    public Book Book { get; set; } = null!;
    public User Member { get; set; } = null!;
    public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
}
