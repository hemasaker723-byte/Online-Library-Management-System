using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using OLMS.Api.Common.Models;
using OLMS.Api.Common.Security;
using OLMS.Api.Data;
using OLMS.Api.Domain.Entities;
using OLMS.Api.Domain.Enums;

namespace OLMS.Api.Modules.Membership;

public sealed class MembershipService : IMembershipService
{
    private readonly OlmsDbContext _db;
    private readonly IPasswordHasher<User> _passwordHasher;
    private readonly IJwtTokenService _jwtTokenService;

    public MembershipService(
        OlmsDbContext db,
        IPasswordHasher<User> passwordHasher,
        IJwtTokenService jwtTokenService)
    {
        _db = db;
        _passwordHasher = passwordHasher;
        _jwtTokenService = jwtTokenService;
    }

    public async Task<ServiceResult<AuthResponseDto>> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        var universityId = request.UniversityId.Trim();
        var name = request.Name.Trim();

        // MEM-8, EXT-4, DB-20: University ID must exist in ValidUniversityIds and not be registered yet
        var validId = await _db.ValidUniversityIds.FirstOrDefaultAsync(v => v.UniversityId == universityId, ct);
        if (validId is null)
            return ServiceResult<AuthResponseDto>.Failure("This university ID is not in the list of valid IDs.", StatusCodes.Status400BadRequest);

        if (validId.Registered || await _db.Users.AnyAsync(u => u.UniversityId == universityId, ct))
            return ServiceResult<AuthResponseDto>.Failure("This university ID is already registered.", StatusCodes.Status409Conflict);

        // MEM-7, DB-6: Assign default membership type
        var defaultType = await _db.MembershipTypes.FirstOrDefaultAsync(m => m.IsDefault, ct);
        if (defaultType is null)
            return ServiceResult<AuthResponseDto>.Failure("Default membership type is not configured.", StatusCodes.Status500InternalServerError);

        var user = new User
        {
            Id = Guid.NewGuid(),
            Name = name,
            UniversityId = universityId,
            Role = UserRole.Member,
            MembershipTypeId = defaultType.Id,
            CreatedDate = DateOnly.FromDateTime(DateTime.UtcNow)
        };
        user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);

        validId.Registered = true;
        _db.Users.Add(user);
        await _db.SaveChangesAsync(ct);

        var token = _jwtTokenService.GenerateToken(user);
        var dto = ToDto(user, defaultType.Name);
        return ServiceResult<AuthResponseDto>.Success(new AuthResponseDto(token, dto), "Registration successful.", StatusCodes.Status201Created);
    }

    public async Task<ServiceResult<AuthResponseDto>> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        var universityId = request.UniversityId.Trim();
        var user = await _db.Users
            .Include(u => u.MembershipType)
            .FirstOrDefaultAsync(u => u.UniversityId == universityId, ct);

        if (user is null)
            return ServiceResult<AuthResponseDto>.Failure("Invalid university ID or password.", StatusCodes.Status401Unauthorized);

        var verification = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (verification == PasswordVerificationResult.Failed)
            return ServiceResult<AuthResponseDto>.Failure("Invalid university ID or password.", StatusCodes.Status401Unauthorized);

        var token = _jwtTokenService.GenerateToken(user);
        var dto = ToDto(user, user.MembershipType?.Name);
        return ServiceResult<AuthResponseDto>.Success(new AuthResponseDto(token, dto), "Logged in successfully.");
    }

    public async Task<UserDto?> GetUserByIdAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await _db.Users
            .AsNoTracking()
            .Include(u => u.MembershipType)
            .FirstOrDefaultAsync(u => u.Id == userId, ct);

        return user is null ? null : ToDto(user, user.MembershipType?.Name);
    }

    public async Task<IReadOnlyList<UserDto>> GetAllMembersAsync(CancellationToken ct = default)
    {
        return await _db.Users
            .AsNoTracking()
            .Include(u => u.MembershipType)
            .Where(u => u.Role == UserRole.Member)
            .OrderBy(u => u.Name)
            .Select(u => ToDto(u, u.MembershipType != null ? u.MembershipType.Name : null))
            .ToListAsync(ct);
    }


    public async Task<ServiceResult<UserDto>> UpdateMemberMembershipTypeAsync(
        Guid memberId,
        Guid membershipTypeId,
        CancellationToken ct = default)
    {
        var member = await _db.Users.FirstOrDefaultAsync(u => u.Id == memberId && u.Role == UserRole.Member, ct);
        if (member is null)
            return ServiceResult<UserDto>.Failure("Member not found.", StatusCodes.Status404NotFound);

        var type = await _db.MembershipTypes.FirstOrDefaultAsync(m => m.Id == membershipTypeId, ct);
        if (type is null)
            return ServiceResult<UserDto>.Failure("Membership type not found.", StatusCodes.Status404NotFound);

        member.MembershipTypeId = type.Id;
        await _db.SaveChangesAsync(ct);

        return ServiceResult<UserDto>.Success(
            ToDto(member, type.Name),
            $"Updated {member.Name}'s membership to {type.Name}.");
    }

    private static UserDto ToDto(User u, string? membershipTypeName) => new(
        u.Id,
        u.Name,
        u.UniversityId,
        u.Role.ToString().ToLowerInvariant(),
        u.MembershipTypeId,
        membershipTypeName,
        u.CreatedDate.ToString("yyyy-MM-dd")
    );
}
