using Microsoft.EntityFrameworkCore;
using OLMS.Api.Common.Models;
using OLMS.Api.Data;
using OLMS.Api.Domain.Entities;
using OLMS.Api.Domain.Enums;

namespace OLMS.Api.Modules.Fines;

public sealed class FineService : IFineService
{
    private readonly OlmsDbContext _db;

    public FineService(OlmsDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// FIN-1..FIN-5, NFR-7, NFR-8, DB-13..DB-15:
    /// Idempotent daily job that recalculates overdueDays * fineRatePerDay for every active overdue loan.
    /// Never duplicates fines when run multiple times on the same day, catches up automatically after missed runs,
    /// and never modifies fines for loans that have already been returned.
    /// </summary>
    public async Task<DailyJobSummaryDto> RunDailyOverdueJobAsync(
        DateOnly? runDateOverride = null,
        CancellationToken ct = default)
    {
        var today = runDateOverride ?? DateOnly.FromDateTime(DateTime.UtcNow);

        var activeOverdueLoans = await _db.Loans
            .Include(l => l.Member)
                .ThenInclude(m => m.MembershipType)
            .Include(l => l.Fine)
            .Where(l => l.ReturnDate == null && l.DueDate < today)
            .ToListAsync(ct);

        var created = 0;
        var updated = 0;

        foreach (var loan in activeOverdueLoans)
        {
            loan.Status = LoanStatus.Overdue;

            var overdueDays = today.DayNumber - loan.DueDate.DayNumber;
            var fineRate = loan.Member.MembershipType?.FineRatePerDay ?? 0m;
            var amount = Math.Round(overdueDays * fineRate, 2, MidpointRounding.AwayFromZero);

            if (loan.Fine is null)
            {
                _db.Fines.Add(new Fine
                {
                    Id = Guid.NewGuid(),
                    LoanId = loan.Id,
                    MemberId = loan.MemberId,
                    OverdueDays = overdueDays,
                    Amount = amount,
                    Status = FineStatus.Unpaid,
                    PaymentDate = null
                });
                created++;
            }
            else if (loan.Fine.Status == FineStatus.Unpaid)
            {
                // DB-14: Recalculated directly (not incrementally added) -> idempotent & self-healing
                if (loan.Fine.OverdueDays != overdueDays || loan.Fine.Amount != amount)
                {
                    loan.Fine.OverdueDays = overdueDays;
                    loan.Fine.Amount = amount;
                    updated++;
                }
            }
        }

        await _db.SaveChangesAsync(ct);
        return new DailyJobSummaryDto(today.ToString("yyyy-MM-dd"), activeOverdueLoans.Count, created, updated);
    }

    public async Task<IReadOnlyList<FineDto>> GetMemberFinesAsync(Guid memberId, CancellationToken ct = default)
    {
        var fines = await _db.Fines
            .AsNoTracking()
            .Include(f => f.Loan).ThenInclude(l => l.Book)
            .Include(f => f.Member)
            .Where(f => f.MemberId == memberId)
            .OrderBy(f => f.Status)
            .ThenByDescending(f => f.OverdueDays)
            .ToListAsync(ct);

        return fines.Select(ToDto).ToList();
    }

    public async Task<IReadOnlyList<FineDto>> GetUnpaidFinesAsync(Guid? memberId = null, CancellationToken ct = default)
    {
        var query = _db.Fines
            .AsNoTracking()
            .Include(f => f.Loan).ThenInclude(l => l.Book)
            .Include(f => f.Member)
            .Where(f => f.Status == FineStatus.Unpaid);

        if (memberId.HasValue)
            query = query.Where(f => f.MemberId == memberId.Value);

        var fines = await query
            .OrderByDescending(f => f.Amount)
            .ToListAsync(ct);

        return fines.Select(ToDto).ToList();
    }

    public async Task<ServiceResult<FineDto>> RecordPaymentAsync(
        Guid fineId,
        DateOnly? todayOverride = null,
        CancellationToken ct = default)
    {
        var today = todayOverride ?? DateOnly.FromDateTime(DateTime.UtcNow);

        var fine = await _db.Fines
            .Include(f => f.Loan).ThenInclude(l => l.Book)
            .Include(f => f.Member)
            .FirstOrDefaultAsync(f => f.Id == fineId, ct);

        if (fine is null)
            return ServiceResult<FineDto>.Failure("Fine not found.", StatusCodes.Status404NotFound);

        if (fine.Status == FineStatus.Paid)
            return ServiceResult<FineDto>.Failure("This fine has already been paid.", StatusCodes.Status409Conflict);

        fine.Status = FineStatus.Paid;
        fine.PaymentDate = today;

        await _db.SaveChangesAsync(ct);
        return ServiceResult<FineDto>.Success(ToDto(fine), "Fine payment recorded.");
    }

    private static FineDto ToDto(Fine f) => new(
        f.Id,
        f.LoanId,
        f.Loan.BookId,
        f.Loan.Book.Title,
        f.MemberId,
        f.Member.Name,
        f.Member.UniversityId,
        f.OverdueDays,
        f.Amount,
        f.Status.ToString(),
        f.PaymentDate?.ToString("yyyy-MM-dd")
    );
}
