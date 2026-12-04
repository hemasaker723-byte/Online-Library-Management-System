using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using OLMS.Api.Domain.Entities;
using OLMS.Api.Modules.Membership;
using OLMS.Tests.TestHelpers;
using Xunit;

namespace OLMS.Tests;

public sealed class MembershipTests
{
    [Fact]
    public async Task Register_RejectsUniversityIdNotInValidList()
    {
        await using var db = await TestDbFactory.CreateSeededContextAsync();
        var service = new MembershipService(db, new PasswordHasher<User>(), TestDbFactory.CreateJwtService());

        var res = await service.RegisterAsync(new RegisterRequest
        {
            Name = "Unknown Student",
            UniversityId = "99999999",
            Password = "password123"
        });

        Assert.False(res.Ok);
        Assert.Equal(400, res.StatusCode);
    }

    [Fact]
    public async Task Register_SucceedsForValidId_HashesPassword_AndAssignsDefaultType()
    {
        await using var db = await TestDbFactory.CreateSeededContextAsync();
        var service = new MembershipService(db, new PasswordHasher<User>(), TestDbFactory.CreateJwtService());

        var res = await service.RegisterAsync(new RegisterRequest
        {
            Name = "Omar Khaled",
            UniversityId = "20230002",
            Password = "securePassword1"
        });

        Assert.True(res.Ok);
        Assert.NotNull(res.Data?.Token);
        Assert.Equal("member", res.Data!.User.Role);
        Assert.Equal("Undergraduate", res.Data.User.MembershipTypeName);

        var storedUser = await db.Users.FirstAsync(u => u.UniversityId == "20230002");
        Assert.NotEqual("securePassword1", storedUser.PasswordHash);

        // Second registration with same ID must fail (MEM-2)
        var second = await service.RegisterAsync(new RegisterRequest
        {
            Name = "Omar Duplicate",
            UniversityId = "20230002",
            Password = "securePassword1"
        });
        Assert.False(second.Ok);
        Assert.Equal(409, second.StatusCode);
    }
}
