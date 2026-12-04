using Microsoft.EntityFrameworkCore;
using OLMS.Api.Modules.Administration;
using OLMS.Tests.TestHelpers;
using Xunit;

namespace OLMS.Tests;

public sealed class AdministrationTests
{
    [Fact]
    public async Task RemoveValidId_RefusesAlreadyRegisteredId()
    {
        await using var db = await TestDbFactory.CreateSeededContextAsync();
        var admin = new AdministrationService(db);

        // 20230001 is seeded as registered
        var refused = await admin.RemoveValidIdAsync("20230001");
        Assert.False(refused.Ok);
        Assert.Equal(409, refused.StatusCode);

        // 20230003 is unregistered -> can be removed
        var ok = await admin.RemoveValidIdAsync("20230003");
        Assert.True(ok.Ok);
    }

    [Fact]
    public async Task UpdatePolicy_PersistsDataDrivenRulesWithoutCodeChanges()
    {
        await using var db = await TestDbFactory.CreateSeededContextAsync();
        var admin = new AdministrationService(db);
        var policy = await db.MembershipTypes.FirstAsync(m => m.IsDefault);

        var updated = await admin.UpdatePolicyAsync(policy.Id, new UpdatePolicyRequest
        {
            BorrowingLimit = 6,
            LoanPeriodDays = 20,
            FineRatePerDay = 3.50m
        });

        Assert.True(updated.Ok);
        Assert.Equal(6, updated.Data!.BorrowingLimit);
        Assert.Equal(20, updated.Data.LoanPeriodDays);
        Assert.Equal(3.50m, updated.Data.FineRatePerDay);
    }
}
