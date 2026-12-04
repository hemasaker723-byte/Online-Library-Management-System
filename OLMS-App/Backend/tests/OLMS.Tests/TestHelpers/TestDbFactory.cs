using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using OLMS.Api.Common.Security;
using OLMS.Api.Data;
using OLMS.Api.Data.Seed;
using OLMS.Api.Domain.Entities;

namespace OLMS.Tests.TestHelpers;

public static class TestDbFactory
{
    public static async Task<OlmsDbContext> CreateSeededContextAsync()
    {
        var options = new DbContextOptionsBuilder<OlmsDbContext>()
            .UseInMemoryDatabase($"OLMS_Test_{Guid.NewGuid():N}")
            .Options;

        var db = new OlmsDbContext(options);
        await db.Database.EnsureCreatedAsync();
        await DbSeeder.SeedAsync(db, new PasswordHasher<User>());
        return db;
    }

    public static IJwtTokenService CreateJwtService()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Issuer"] = "NorthgateOLMS.Test",
                ["Jwt:Audience"] = "NorthgateOLMS.TestClient",
                ["Jwt:Key"] = "TEST_SECRET_KEY_MINIMUM_32_CHARACTERS_LONG_12345!",
                ["Jwt:InactivityTimeoutMinutes"] = "30"
            })
            .Build();
        return new JwtTokenService(config);
    }
}
