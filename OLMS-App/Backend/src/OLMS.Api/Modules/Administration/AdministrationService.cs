using Microsoft.EntityFrameworkCore;
using OLMS.Api.Common.Models;
using OLMS.Api.Data;
using OLMS.Api.Domain.Entities;

namespace OLMS.Api.Modules.Administration;

public sealed class AdministrationService : IAdministrationService
{
    private readonly OlmsDbContext _db;

    public AdministrationService(OlmsDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<MembershipTypeDto>> GetPoliciesAsync(CancellationToken ct = default)
    {
        return await _db.MembershipTypes
            .AsNoTracking()
            .OrderByDescending(m => m.IsDefault)
            .ThenBy(m => m.Name)
            .Select(m => new MembershipTypeDto(
                m.Id, m.Name, m.BorrowingLimit, m.LoanPeriodDays, m.FineRatePerDay, m.IsDefault))
            .ToListAsync(ct);
    }

    public async Task<ServiceResult<MembershipTypeDto>> UpdatePolicyAsync(
        Guid id,
        UpdatePolicyRequest request,
        CancellationToken ct = default)
    {
        var policy = await _db.MembershipTypes.FirstOrDefaultAsync(m => m.Id == id, ct);
        if (policy is null)
            return ServiceResult<MembershipTypeDto>.Failure("Membership type not found.", StatusCodes.Status404NotFound);

        // ADM-4 & ADM-5: Changes apply to new loans and new fines going forward
        policy.BorrowingLimit = request.BorrowingLimit;
        policy.LoanPeriodDays = request.LoanPeriodDays;
        policy.FineRatePerDay = Math.Round(request.FineRatePerDay, 2, MidpointRounding.AwayFromZero);

        await _db.SaveChangesAsync(ct);

        var dto = new MembershipTypeDto(
            policy.Id, policy.Name, policy.BorrowingLimit, policy.LoanPeriodDays, policy.FineRatePerDay, policy.IsDefault);
        return ServiceResult<MembershipTypeDto>.Success(dto, $"Updated policy for {policy.Name}.");
    }

    public async Task<IReadOnlyList<ValidUniversityIdDto>> GetValidIdsAsync(CancellationToken ct = default)
    {
        return await _db.ValidUniversityIds
            .AsNoTracking()
            .OrderBy(v => v.UniversityId)
            .Select(v => new ValidUniversityIdDto(v.UniversityId, v.StudentName, v.Registered))
            .ToListAsync(ct);
    }

    public async Task<ServiceResult<IReadOnlyList<ValidUniversityIdDto>>> AddValidIdsAsync(
        IEnumerable<AddValidIdRequest> items,
        CancellationToken ct = default)
    {
        var normalized = items
            .Where(i => !string.IsNullOrWhiteSpace(i.UniversityId))
            .Select(i => new { Id = i.UniversityId.Trim(), Name = i.StudentName.Trim() })
            .GroupBy(i => i.Id, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First())
            .ToList();

        if (normalized.Count == 0)
            return ServiceResult<IReadOnlyList<ValidUniversityIdDto>>.Failure("No valid university IDs provided.");

        var existingIds = await _db.ValidUniversityIds
            .Select(v => v.UniversityId)
            .ToListAsync(ct);
        var existingSet = new HashSet<string>(existingIds, StringComparer.OrdinalIgnoreCase);

        var added = new List<ValidUniversityId>();
        foreach (var item in normalized)
        {
            if (existingSet.Contains(item.Id))
                continue;

            var entity = new ValidUniversityId
            {
                UniversityId = item.Id,
                StudentName = item.Name,
                Registered = false
            };
            _db.ValidUniversityIds.Add(entity);
            added.Add(entity);
        }

        if (added.Count == 0)
            return ServiceResult<IReadOnlyList<ValidUniversityIdDto>>.Failure(
                "All provided university IDs already exist in the valid ID list.",
                StatusCodes.Status409Conflict);

        await _db.SaveChangesAsync(ct);

        var resultDtos = added.Select(v => new ValidUniversityIdDto(v.UniversityId, v.StudentName, v.Registered)).ToList();
        return ServiceResult<IReadOnlyList<ValidUniversityIdDto>>.Success(
            resultDtos,
            $"Added {added.Count} valid university ID(s).",
            StatusCodes.Status201Created);
    }

    public async Task<ServiceResult<bool>> RemoveValidIdAsync(string universityId, CancellationToken ct = default)
    {
        var trimmed = universityId.Trim();
        var entity = await _db.ValidUniversityIds.FirstOrDefaultAsync(v => v.UniversityId == trimmed, ct);
        if (entity is null)
            return ServiceResult<bool>.Failure("University ID not found.", StatusCodes.Status404NotFound);

        // ADM-7: A valid ID that is already registered cannot be removed
        if (entity.Registered)
            return ServiceResult<bool>.Failure(
                "Cannot remove a university ID that is already registered by a member.",
                StatusCodes.Status409Conflict);

        _db.ValidUniversityIds.Remove(entity);
        await _db.SaveChangesAsync(ct);

        return ServiceResult<bool>.Success(true, $"Removed university ID '{trimmed}'.");
    }
}
