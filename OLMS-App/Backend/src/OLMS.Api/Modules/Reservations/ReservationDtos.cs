using System.ComponentModel.DataAnnotations;

namespace OLMS.Api.Modules.Reservations;

public sealed record ReservationDto(
    Guid Id,
    Guid BookId,
    string BookTitle,
    Guid MemberId,
    string MemberName,
    string CreatedAt,
    string Status,
    int? QueuePosition
);

public sealed record NotificationDto(
    Guid Id,
    Guid MemberId,
    Guid ReservationId,
    string Message,
    bool Read,
    string CreatedDate
);

public sealed class CreateReservationRequest
{
    [Required]
    public Guid BookId { get; set; }
}
