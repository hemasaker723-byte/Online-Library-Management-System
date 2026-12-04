using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using OLMS.Api.Domain.Entities;
using OLMS.Api.Domain.Enums;

namespace OLMS.Api.Data.Seed;

public static class DbSeeder
{
    public static async Task SeedAsync(OlmsDbContext db, IPasswordHasher<User> hasher, CancellationToken ct = default)
    {
        // 1. Seed MembershipTypes (DB-6, DB-7, NFR-19)
        if (!await db.MembershipTypes.AnyAsync(ct))
        {
            var undergraduate = new MembershipType
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                Name = "Undergraduate",
                BorrowingLimit = 3,
                LoanPeriodDays = 14,
                FineRatePerDay = 2.00m,
                IsDefault = true
            };
            var postgraduate = new MembershipType
            {
                Id = Guid.Parse("22222222-2222-2222-2222-222222222222"),
                Name = "Postgraduate",
                BorrowingLimit = 5,
                LoanPeriodDays = 21,
                FineRatePerDay = 2.00m,
                IsDefault = false
            };
            var faculty = new MembershipType
            {
                Id = Guid.Parse("33333333-3333-3333-3333-333333333333"),
                Name = "Faculty",
                BorrowingLimit = 8,
                LoanPeriodDays = 30,
                FineRatePerDay = 1.50m,
                IsDefault = false
            };
            db.MembershipTypes.AddRange(undergraduate, postgraduate, faculty);
            await db.SaveChangesAsync(ct);
        }

        // 2. Seed ValidUniversityIds (Phase 1 SRS + Frontend demo accounts)
        if (!await db.ValidUniversityIds.AnyAsync(ct))
        {
            db.ValidUniversityIds.AddRange(
                new ValidUniversityId { UniversityId = "20230001", StudentName = "Sara Ahmed", Registered = true },
                new ValidUniversityId { UniversityId = "20230002", StudentName = "Omar Khaled", Registered = false },
                new ValidUniversityId { UniversityId = "20230003", StudentName = "Mona Hassan", Registered = false },
                new ValidUniversityId { UniversityId = "20240001", StudentName = "Youssef Ali", Registered = false },
                new ValidUniversityId { UniversityId = "20240002", StudentName = "Nour Ibrahim", Registered = false }
            );
            await db.SaveChangesAsync(ct);
        }

        // 3. Seed Librarian & Demo Member (MEM-6: Librarian created directly in DB)
        if (!await db.Users.AnyAsync(ct))
        {
            var defaultType = await db.MembershipTypes.FirstAsync(m => m.IsDefault, ct);
            var today = DateOnly.FromDateTime(DateTime.UtcNow);

            var librarian = new User
            {
                Id = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
                Name = "Northgate Head Librarian",
                UniversityId = "LIB001",
                Role = UserRole.Librarian,
                MembershipTypeId = null,
                CreatedDate = today
            };
            librarian.PasswordHash = hasher.HashPassword(librarian, "admin123");

            var demoMember = new User
            {
                Id = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
                Name = "Sara Ahmed",
                UniversityId = "20230001",
                Role = UserRole.Member,
                MembershipTypeId = defaultType.Id,
                CreatedDate = today
            };
            demoMember.PasswordHash = hasher.HashPassword(demoMember, "member123");

            db.Users.AddRange(librarian, demoMember);
            await db.SaveChangesAsync(ct);
        }

        // 4. Seed initial sample books
        if (!await db.Books.AnyAsync(ct))
        {
            db.Books.AddRange(
                new Book
                {
                    Id = Guid.NewGuid(),
                    Title = "Software Engineering",
                    Author = "Ian Sommerville",
                    Isbn = "978-0133943030",
                    Category = "Computer Science",
                    Language = "English",
                    Year = 2015,
                    Status = BookStatus.Available
                },
                new Book
                {
                    Id = Guid.NewGuid(),
                    Title = "Clean Architecture",
                    Author = "Robert C. Martin",
                    Isbn = "978-0134494166",
                    Category = "Computer Science",
                    Language = "English",
                    Year = 2017,
                    Status = BookStatus.Available
                },
                new Book
                {
                    Id = Guid.NewGuid(),
                    Title = "Designing Data-Intensive Applications",
                    Author = "Martin Kleppmann",
                    Isbn = "978-1449373320",
                    Category = "Databases",
                    Language = "English",
                    Year = 2017,
                    Status = BookStatus.Available
                },
                new Book
                {
                    Id = Guid.NewGuid(),
                    Title = "Introduction to Algorithms",
                    Author = "Thomas H. Cormen",
                    Isbn = "978-0262046305",
                    Category = "Algorithms",
                    Language = "English",
                    Year = 2022,
                    Status = BookStatus.Available
                },
                new Book
                {
                    Id = Guid.NewGuid(),
                    Title = "Database System Concepts",
                    Author = "Abraham Silberschatz",
                    Isbn = "978-0078022159",
                    Category = "Databases",
                    Language = "English",
                    Year = 2019,
                    Status = BookStatus.Available
                },
                new Book
                {
                    Id = Guid.NewGuid(),
                    Title = "Operating System Concepts",
                    Author = "Abraham Silberschatz",
                    Isbn = "978-1119800361",
                    Category = "Systems",
                    Language = "English",
                    Year = 2021,
                    Status = BookStatus.Available
                }
            );
            await db.SaveChangesAsync(ct);
        }
    }
}
