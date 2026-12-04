using OLMS.Api.Common.Models;

namespace OLMS.Api.Modules.Reservations;

public interface IReservationService
{
    Task<ServiceResult<ReservationDto>> ReserveBookAsync(Guid memberId, Guid bookId, CancellationToken ct = default);
    Task<IReadOnlyList<ReservationDto>> GetMemberReservationsAsync(Guid memberId, CancellationToken ct = default);
    Task<IReadOnlyList<ReservationDto>> GetBookWaitingListAsync(Guid bookId, CancellationToken ct = default);
    Task<IReadOnlyList<NotificationDto>> GetMemberNotificationsAsync(Guid memberId, CancellationToken ct = default);
    Task<ServiceResult<NotificationDto>> MarkNotificationReadAsync(Guid notificationId, Guid memberId, CancellationToken ct = default);
}
