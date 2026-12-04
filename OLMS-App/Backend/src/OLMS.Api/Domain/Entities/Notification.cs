namespace OLMS.Api.Domain.Entities;

public class Notification
{
    public Guid Id { get; set; }
    public Guid MemberId { get; set; }
    public Guid ReservationId { get; set; }
    public string Message { get; set; } = string.Empty;
    public bool Read { get; set; }
    public DateOnly CreatedDate { get; set; }

    public User Member { get; set; } = null!;
    public Reservation Reservation { get; set; } = null!;
}
