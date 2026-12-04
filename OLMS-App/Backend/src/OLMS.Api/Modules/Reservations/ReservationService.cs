using System.Data;
using Microsoft.EntityFrameworkCore;
using OLMS.Api.Common.Models;
using OLMS.Api.Data;
using OLMS.Api.Domain.Entities;
using OLMS.Api.Domain.Enums;

namespace OLMS.Api.Modules.Reservations;

public sealed class ReservationService : IReservationService
{
    private readonly OlmsDbContext _db;

    public ReservationService(OlmsDbContext db)
    {
        _db = db;
    }

    public async Task<ServiceResult<ReservationDto>> ReserveBookAsync(
        Guid memberId,
        Guid bookId,
        CancellationToken ct = default)
    {
        var isRelational = _db.Database.IsRelational();

        // DB-22 & NFR-6: Serializable transaction preserves strict FIFO reservation timestamp ordering
        await using var tx = isRelational
            ? await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct)
            : null;

        var book = await _db.Books.FirstOrDefaultAsync(b => b.Id == bookId, ct);
        if (book is null)
            return ServiceResult<ReservationDto>.Failure("Book not found.", StatusCodes.Status404NotFound);

        var member = await _db.Users.FirstOrDefaultAsync(u => u.Id == memberId && u.Role == UserRole.Member, ct);
        if (member is null)
            return ServiceResult<ReservationDto>.Failure("Member not found.", StatusCodes.Status404NotFound);

        // RES-1: Only reserve when book is not Available (Borrowed or Ready)
        if (book.Status == BookStatus.Available)
        {
            return ServiceResult<ReservationDto>.Failure(
                "This book is currently available. You can borrow it directly from the librarian.",
                StatusCodes.Status409Conflict);
        }

        // RES-2: Refuse if member already has the book borrowed
        var alreadyBorrowed = await _db.Loans.AnyAsync(
            l => l.BookId == bookId && l.MemberId == memberId && l.ReturnDate == null, ct);
        if (alreadyBorrowed)
        {
            return ServiceResult<ReservationDto>.Failure(
                "You already have this book borrowed.",
                StatusCodes.Status409Conflict);
        }

        // RES-2 & DB-12: Refuse if member already has an open reservation (Waiting or Ready)
        var alreadyReserved = await _db.Reservations.AnyAsync(
            r => r.BookId == bookId && r.MemberId == memberId &&
                 (r.Status == ReservationStatus.Waiting || r.Status == ReservationStatus.Ready), ct);
        if (alreadyReserved)
        {
            return ServiceResult<ReservationDto>.Failure(
                "You already have an active reservation for this book.",
                StatusCodes.Status409Conflict);
        }

        // RES-3 & DB-11: Exact UTC timestamp
        var reservation = new Reservation
        {
            Id = Guid.NewGuid(),
            BookId = bookId,
            MemberId = memberId,
            CreatedAt = DateTime.UtcNow,
            Status = ReservationStatus.Waiting
        };

        _db.Reservations.Add(reservation);
        await _db.SaveChangesAsync(ct);

        var queuePosition = await _db.Reservations.CountAsync(
            r => r.BookId == bookId &&
                 (r.Status == ReservationStatus.Waiting || r.Status == ReservationStatus.Ready) &&
                 (r.CreatedAt < reservation.CreatedAt || (r.CreatedAt == reservation.CreatedAt && r.Id.CompareTo(reservation.Id) <= 0)),
            ct);

        if (tx is not null)
            await tx.CommitAsync(ct);

        var dto = new ReservationDto(
            reservation.Id,
            reservation.BookId,
            book.Title,
            reservation.MemberId,
            member.Name,
            reservation.CreatedAt.ToString("O"),
            reservation.Status.ToString(),
            queuePosition);

        return ServiceResult<ReservationDto>.Success(
            dto,
            $"Reserved '{book.Title}'. You are #{queuePosition} in the waiting list.",
            StatusCodes.Status201Created);
    }

    public async Task<IReadOnlyList<ReservationDto>> GetMemberReservationsAsync(Guid memberId, CancellationToken ct = default)
    {
        var memberReservations = await _db.Reservations
            .AsNoTracking()
            .Include(r => r.Book)
            .Include(r => r.Member)
            .Where(r => r.MemberId == memberId)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync(ct);

        var activeBookIds = memberReservations
            .Where(r => r.Status != ReservationStatus.Completed)
            .Select(r => r.BookId)
            .Distinct()
            .ToList();

        var activeQueues = await _db.Reservations
            .AsNoTracking()
            .Where(r => activeBookIds.Contains(r.BookId) &&
                        (r.Status == ReservationStatus.Waiting || r.Status == ReservationStatus.Ready))
            .OrderBy(r => r.CreatedAt)
            .ThenBy(r => r.Id)
            .ToListAsync(ct);

        var queuesByBook = activeQueues
            .GroupBy(r => r.BookId)
            .ToDictionary(g => g.Key, g => g.Select((r, idx) => (r.Id, Pos: idx + 1)).ToDictionary(x => x.Id, x => x.Pos));

        return memberReservations.Select(r =>
        {
            int? pos = null;
            if (r.Status != ReservationStatus.Completed &&
                queuesByBook.TryGetValue(r.BookId, out var map) &&
                map.TryGetValue(r.Id, out var p))
            {
                pos = p;
            }

            return new ReservationDto(
                r.Id,
                r.BookId,
                r.Book.Title,
                r.MemberId,
                r.Member.Name,
                r.CreatedAt.ToString("O"),
                r.Status.ToString(),
                pos);
        }).ToList();
    }

    public async Task<IReadOnlyList<ReservationDto>> GetBookWaitingListAsync(Guid bookId, CancellationToken ct = default)
    {
        var waiting = await _db.Reservations
            .AsNoTracking()
            .Include(r => r.Book)
            .Include(r => r.Member)
            .Where(r => r.BookId == bookId &&
                        (r.Status == ReservationStatus.Waiting || r.Status == ReservationStatus.Ready))
            .OrderBy(r => r.CreatedAt)
            .ThenBy(r => r.Id)
            .ToListAsync(ct);

        return waiting.Select((r, idx) => new ReservationDto(
            r.Id,
            r.BookId,
            r.Book.Title,
            r.MemberId,
            r.Member.Name,
            r.CreatedAt.ToString("O"),
            r.Status.ToString(),
            idx + 1)).ToList();
    }

    public async Task<IReadOnlyList<NotificationDto>> GetMemberNotificationsAsync(Guid memberId, CancellationToken ct = default)
    {
        return await _db.Notifications
            .AsNoTracking()
            .Where(n => n.MemberId == memberId)
            .OrderByDescending(n => n.CreatedDate)
            .Select(n => new NotificationDto(
                n.Id,
                n.MemberId,
                n.ReservationId,
                n.Message,
                n.Read,
                n.CreatedDate.ToString("yyyy-MM-dd")))
            .ToListAsync(ct);
    }

    public async Task<ServiceResult<NotificationDto>> MarkNotificationReadAsync(
        Guid notificationId,
        Guid memberId,
        CancellationToken ct = default)
    {
        var notification = await _db.Notifications.FirstOrDefaultAsync(n => n.Id == notificationId, ct);
        if (notification is null)
            return ServiceResult<NotificationDto>.Failure("Notification not found.", StatusCodes.Status404NotFound);

        // NFR-10: Ownership validation
        if (notification.MemberId != memberId)
            return ServiceResult<NotificationDto>.Failure("You can only modify your own notifications.", StatusCodes.Status403Forbidden);

        notification.Read = true;
        await _db.SaveChangesAsync(ct);

        var dto = new NotificationDto(
            notification.Id,
            notification.MemberId,
            notification.ReservationId,
            notification.Message,
            notification.Read,
            notification.CreatedDate.ToString("yyyy-MM-dd"));

        return ServiceResult<NotificationDto>.Success(dto, "Notification marked as read.");
    }
}
