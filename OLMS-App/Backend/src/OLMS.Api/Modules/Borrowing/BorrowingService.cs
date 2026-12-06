using System.Data;
using Microsoft.EntityFrameworkCore;
using OLMS.Api.Common.Models;
using OLMS.Api.Data;
using OLMS.Api.Domain.Entities;
using OLMS.Api.Domain.Enums;

namespace OLMS.Api.Modules.Borrowing;

public sealed class BorrowingService : IBorrowingService
{
    private readonly OlmsDbContext _db;

    public BorrowingService(OlmsDbContext db)
    {
        _db = db;
    }

    public async Task<ServiceResult<LoanDto>> IssueBookAsync(
        IssueBookRequest request,
        DateOnly? todayOverride = null,
        CancellationToken ct = default)
    {
        var today = todayOverride ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var isRelational = _db.Database.IsRelational();

        // DB-22 & DB-23: Run inside a serializable transaction when using SQL Server
        await using var tx = isRelational
            ? await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct)
            : null;

        var book = await _db.Books.FirstOrDefaultAsync(b => b.Id == request.BookId, ct);
        if (book is null)
            return ServiceResult<LoanDto>.Failure("Book not found.", StatusCodes.Status404NotFound);

        var member = await _db.Users
            .Include(u => u.MembershipType)
            .FirstOrDefaultAsync(u => u.Id == request.MemberId && u.Role == UserRole.Member, ct);
        if (member is null || member.MembershipType is null)
            return ServiceResult<LoanDto>.Failure("Member not found.", StatusCodes.Status404NotFound);

        // BOR-2: Check if book is already borrowed
        if (book.Status == BookStatus.Borrowed ||
            await _db.Loans.AnyAsync(l => l.BookId == book.Id && l.ReturnDate == null, ct))
        {
            return ServiceResult<LoanDto>.Failure("This book is already borrowed.", StatusCodes.Status409Conflict);
        }

        // RES-4 & RES-6: If book is Ready, only the member holding the Ready reservation can borrow it
        Reservation? readyReservation = null;
        if (book.Status == BookStatus.Ready)
        {
            readyReservation = await _db.Reservations
                .Where(r => r.BookId == book.Id && r.Status == ReservationStatus.Ready)
                .OrderBy(r => r.CreatedAt)
                .FirstOrDefaultAsync(ct);

            if (readyReservation is not null && readyReservation.MemberId != member.Id)
            {
                return ServiceResult<LoanDto>.Failure(
                    "This book is held as Ready for the first member in its reservation waiting list.",
                    StatusCodes.Status409Conflict);
            }
        }

        // BOR-2: Refuse if member has any unpaid fine
        var hasUnpaidFines = await _db.Fines.AnyAsync(
            f => f.MemberId == member.Id && f.Status == FineStatus.Unpaid, ct);
        if (hasUnpaidFines)
        {
            return ServiceResult<LoanDto>.Failure(
                "Member has unpaid fines and cannot borrow books until they are paid.",
                StatusCodes.Status409Conflict);
        }

        // BOR-2: Refuse if member reached borrowing limit
        var activeLoanCount = await _db.Loans.CountAsync(
            l => l.MemberId == member.Id && l.ReturnDate == null, ct);
        if (activeLoanCount >= member.MembershipType.BorrowingLimit)
        {
            return ServiceResult<LoanDto>.Failure(
                $"Member has reached their borrowing limit ({member.MembershipType.BorrowingLimit} books).",
                StatusCodes.Status409Conflict);
        }

        // BOR-3 & DB-10: Save due date = issue date + loan period
        var loan = new Loan
        {
            Id = Guid.NewGuid(),
            BookId = book.Id,
            MemberId = member.Id,
            IssueDate = today,
            DueDate = today.AddDays(member.MembershipType.LoanPeriodDays),
            ReturnDate = null,
            Status = LoanStatus.OnTime
        };

        book.Status = BookStatus.Borrowed;

        if (readyReservation is not null)
        {
            readyReservation.Status = ReservationStatus.Completed; // RES-6
        }

        _db.Loans.Add(loan);
        await _db.SaveChangesAsync(ct);

        if (tx is not null)
            await tx.CommitAsync(ct);

        return ServiceResult<LoanDto>.Success(
            ToDto(loan, book.Title, member.Name, member.UniversityId, today),
            $"Issued '{book.Title}' to {member.Name}. Due on {loan.DueDate:yyyy-MM-dd}.",
            StatusCodes.Status201Created);
    }

    public async Task<ServiceResult<LoanDto>> ReturnBookAsync(
        Guid loanId,
        DateOnly? todayOverride = null,
        CancellationToken ct = default)
    {
        var today = todayOverride ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var isRelational = _db.Database.IsRelational();

        // DB-22: Return + reservation promotion + notification in one transaction
        await using var tx = isRelational
            ? await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct)
            : null;

        var loan = await _db.Loans
            .Include(l => l.Book)
            .Include(l => l.Member)
            .FirstOrDefaultAsync(l => l.Id == loanId, ct);

        if (loan is null)
            return ServiceResult<LoanDto>.Failure("Loan not found.", StatusCodes.Status404NotFound);

        if (loan.ReturnDate is not null)
            return ServiceResult<LoanDto>.Failure("This loan has already been returned.", StatusCodes.Status409Conflict);

        loan.ReturnDate = today;
        loan.Status = LoanStatus.Returned; // FIN-5 & DB-15: Fine stops growing once returned

        // RES-3, RES-4, RES-5, NOT-3: Promote first waiting reservation FIFO
        var nextReservation = await _db.Reservations
            .Where(r => r.BookId == loan.BookId && r.Status == ReservationStatus.Waiting)
            .OrderBy(r => r.CreatedAt)
            .ThenBy(r => r.Id)
            .FirstOrDefaultAsync(ct);

        string message;
        if (nextReservation is not null)
        {
            nextReservation.Status = ReservationStatus.Ready;
            loan.Book.Status = BookStatus.Ready;

            _db.Notifications.Add(new Notification
            {
                Id = Guid.NewGuid(),
                MemberId = nextReservation.MemberId,
                ReservationId = nextReservation.Id,
                Message = $"Your reserved book '{loan.Book.Title}' is now ready for pickup.",
                Read = false,
                CreatedDate = today
            });

            message = $"Returned '{loan.Book.Title}'. Book is now Ready for the next member in the waiting list.";
        }
        else
        {
            loan.Book.Status = BookStatus.Available; // BOR-4
            message = $"Returned '{loan.Book.Title}'. Book is now Available.";
        }

        await _db.SaveChangesAsync(ct);

        if (tx is not null)
            await tx.CommitAsync(ct);

        return ServiceResult<LoanDto>.Success(
            ToDto(loan, loan.Book.Title, loan.Member.Name, loan.Member.UniversityId, today),
            message);
    }

    public async Task<ServiceResult<LoanDto>> RenewLoanAsync(
        Guid loanId,
        Guid memberId,
        DateOnly? todayOverride = null,
        CancellationToken ct = default)
    {
        var today = todayOverride ?? DateOnly.FromDateTime(DateTime.UtcNow);

        var loan = await _db.Loans
            .Include(l => l.Book)
            .Include(l => l.Member)
                .ThenInclude(m => m.MembershipType)
            .FirstOrDefaultAsync(l => l.Id == loanId, ct);

        if (loan is null)
            return ServiceResult<LoanDto>.Failure("Loan not found.", StatusCodes.Status404NotFound);

        // NFR-10: Ownership check
        if (loan.MemberId != memberId)
            return ServiceResult<LoanDto>.Failure("You can only renew your own loans.", StatusCodes.Status403Forbidden);

        if (loan.ReturnDate is not null)
            return ServiceResult<LoanDto>.Failure("Cannot renew a book that has already been returned.", StatusCodes.Status409Conflict);

        // BOR-7: Refuse if overdue
        if (loan.Status == LoanStatus.Overdue || today > loan.DueDate)
            return ServiceResult<LoanDto>.Failure("Cannot renew an overdue loan.", StatusCodes.Status409Conflict);

        // BOR-7: Refuse if another member has reserved the book
        var hasWaitingReservations = await _db.Reservations.AnyAsync(
            r => r.BookId == loan.BookId && (r.Status == ReservationStatus.Waiting || r.Status == ReservationStatus.Ready), ct);
        if (hasWaitingReservations)
            return ServiceResult<LoanDto>.Failure("Cannot renew because another member is waiting for this book.", StatusCodes.Status409Conflict);

        if (loan.Member.MembershipType is null)
            return ServiceResult<LoanDto>.Failure("Membership policy not found.", StatusCodes.Status500InternalServerError);

        // Enforce maximum of 1 renewal per loan
        if (loan.DueDate > loan.IssueDate.AddDays(loan.Member.MembershipType.LoanPeriodDays))
            return ServiceResult<LoanDto>.Failure(
                "This loan has already been renewed once and cannot be renewed again.",
                StatusCodes.Status409Conflict);

        // BOR-6: new due date = old due date + loan period
        loan.DueDate = loan.DueDate.AddDays(loan.Member.MembershipType.LoanPeriodDays);
        await _db.SaveChangesAsync(ct);

        return ServiceResult<LoanDto>.Success(
            ToDto(loan, loan.Book.Title, loan.Member.Name, loan.Member.UniversityId, today),
            $"Loan renewed. New due date is {loan.DueDate:yyyy-MM-dd}.");
    }

    public async Task<IReadOnlyList<LoanDto>> GetMemberLoansAsync(
        Guid memberId,
        DateOnly? todayOverride = null,
        CancellationToken ct = default)
    {
        var today = todayOverride ?? DateOnly.FromDateTime(DateTime.UtcNow);

        var loans = await _db.Loans
            .AsNoTracking()
            .Include(l => l.Book)
            .Include(l => l.Member)
            .Where(l => l.MemberId == memberId)
            .OrderByDescending(l => l.IssueDate)
            .ThenBy(l => l.Id)
            .ToListAsync(ct);

        return loans.Select(l => ToDto(l, l.Book.Title, l.Member.Name, l.Member.UniversityId, today)).ToList();
    }

    public async Task<IReadOnlyList<LoanDto>> GetActiveLoansAsync(
        DateOnly? todayOverride = null,
        CancellationToken ct = default)
    {
        var today = todayOverride ?? DateOnly.FromDateTime(DateTime.UtcNow);

        var loans = await _db.Loans
            .AsNoTracking()
            .Include(l => l.Book)
            .Include(l => l.Member)
            .Where(l => l.ReturnDate == null)
            .OrderBy(l => l.DueDate)
            .ThenBy(l => l.Id)
            .ToListAsync(ct);

        return loans.Select(l => ToDto(l, l.Book.Title, l.Member.Name, l.Member.UniversityId, today)).ToList();
    }

    private static LoanDto ToDto(Loan l, string bookTitle, string memberName, string memberUniversityId, DateOnly today)
    {
        string displayStatus = l.ReturnDate is not null
            ? "Returned"
            : (l.Status == LoanStatus.Overdue || today > l.DueDate ? "Overdue" : "On time");

        return new LoanDto(
            l.Id,
            l.BookId,
            bookTitle,
            l.MemberId,
            memberName,
            memberUniversityId,
            l.IssueDate.ToString("yyyy-MM-dd"),
            l.DueDate.ToString("yyyy-MM-dd"),
            l.ReturnDate?.ToString("yyyy-MM-dd"),
            displayStatus
        );
    }
}
