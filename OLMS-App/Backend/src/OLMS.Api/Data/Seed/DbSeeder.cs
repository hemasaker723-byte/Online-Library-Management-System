using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using OLMS.Api.Domain.Entities;
using OLMS.Api.Domain.Enums;
using OLMS.Api.Modules.Catalog;

namespace OLMS.Api.Data.Seed;

public static class DbSeeder
{
    public static async Task SeedAsync(OlmsDbContext db, IPasswordHasher<User> hasher, CancellationToken ct = default)
    {
        // 1. Seed MembershipTypes
        if (!await db.MembershipTypes.AnyAsync(ct))
        {
            db.MembershipTypes.AddRange(
                new MembershipType
                {
                    Id = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                    Name = "Undergraduate",
                    BorrowingLimit = 3,
                    LoanPeriodDays = 14,
                    FineRatePerDay = 2.00m,
                    IsDefault = true
                },
                new MembershipType
                {
                    Id = Guid.Parse("22222222-2222-2222-2222-222222222222"),
                    Name = "Postgraduate",
                    BorrowingLimit = 5,
                    LoanPeriodDays = 21,
                    FineRatePerDay = 2.00m,
                    IsDefault = false
                },
                new MembershipType
                {
                    Id = Guid.Parse("33333333-3333-3333-3333-333333333333"),
                    Name = "Faculty",
                    BorrowingLimit = 8,
                    LoanPeriodDays = 30,
                    FineRatePerDay = 1.50m,
                    IsDefault = false
                }
            );
            await db.SaveChangesAsync(ct);
        }

        // 2. Seed ValidUniversityIds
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

        // 3. Seed Librarian & Demo Member (and rename existing librarian if needed)
        if (!await db.Users.AnyAsync(ct))
        {
            var defaultType = await db.MembershipTypes.FirstAsync(m => m.IsDefault, ct);
            var today = DateOnly.FromDateTime(DateTime.UtcNow);

            var librarian = new User
            {
                Id = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
                Name = "Hurghada Head Librarian",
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
        else
        {
            var oldLib = await db.Users.FirstOrDefaultAsync(u => u.UniversityId == "LIB001" && u.Name.Contains("Northgate"), ct);
            if (oldLib is not null)
            {
                oldLib.Name = "Hurghada Head Librarian";
                await db.SaveChangesAsync(ct);
            }
        }

        // 4. Safely merge all legacy tech categories into "Programming" without losing any existing books
        var existingBooks = await db.Books.ToListAsync(ct);
        var mergedAny = false;
        foreach (var existing in existingBooks)
        {
            if (!LibraryCategories.IsValid(existing.Category))
            {
                existing.Category = "Programming";
                mergedAny = true;
            }
        }
        if (mergedAny)
        {
            await db.SaveChangesAsync(ct);
        }

        // 5. Idempotent seed for all 41 catalog books (Programming + 7 new categories, 5+ books each)
        var seedBooks = new (string Slug, string Title, string Author, string Isbn, string Category, string Language, int Year)[]
        {
            // Programming (6)
            ("book-01", "Software Engineering", "Ian Sommerville", "978-0133943030", "Programming", "English", 2015),
            ("book-02", "Clean Architecture", "Robert C. Martin", "978-0134494166", "Programming", "English", 2017),
            ("book-03", "Designing Data-Intensive Applications", "Martin Kleppmann", "978-1449373320", "Programming", "English", 2017),
            ("book-04", "Introduction to Algorithms", "Thomas H. Cormen", "978-0262046305", "Programming", "English", 2022),
            ("book-05", "Database System Concepts", "Abraham Silberschatz", "978-0078022159", "Programming", "English", 2019),
            ("book-06", "Operating System Concepts", "Abraham Silberschatz", "978-1119800361", "Programming", "English", 2021),

            // History (5)
            ("book-07", "Sapiens: A Brief History of Humankind", "Yuval Noah Harari", "978-1784873646", "History", "English", 2019),
            ("book-08", "Guns, Germs, and Steel", "Jared Diamond", "978-0393317558", "History", "English", 1999),
            ("book-09", "The Silk Roads: A New History of the World", "Peter Frankopan", "978-1101912379", "History", "English", 2017),
            ("book-10", "مقدمة ابن خلدون", "عبد الرحمن بن خلدون", "978-9770910566", "History", "Arabic", 2004),
            ("book-11", "البداية والنهاية", "ابن كثير", "978-9953340418", "History", "Arabic", 2003),

            // Religion (5)
            ("book-12", "الرحيق المختوم", "صفي الرحمن المباركفوري", "978-9960899558", "Religion", "Arabic", 2002),
            ("book-13", "إحياء علوم الدين", "أبو حامد الغزالي", "978-2745102560", "Religion", "Arabic", 2005),
            ("book-14", "رياض الصالحين", "يحيى بن شرف النووي", "978-9960897387", "Religion", "Arabic", 2004),
            ("book-15", "In the Footsteps of the Prophet", "Tariq Ramadan", "978-0195308808", "Religion", "English", 2007),
            ("book-16", "No god but God", "Reza Aslan", "978-0812982442", "Religion", "English", 2011),

            // Science (5)
            ("book-17", "A Brief History of Time", "Stephen Hawking", "978-0553380163", "Science", "English", 1998),
            ("book-18", "The Selfish Gene", "Richard Dawkins", "978-0198788607", "Science", "English", 2016),
            ("book-19", "On the Origin of Species", "Charles Darwin", "978-0789022158", "Science", "English", 2004),
            ("book-20", "Cosmos", "Carl Sagan", "978-0345539434", "Science", "English", 2013),
            ("book-21", "الكون", "كارل ساغان", "978-9777650892", "Science", "Arabic", 2015),

            // Literature (5)
            ("book-22", "1984 (Nineteen Eighty-Four)", "George Orwell", "978-0451524935", "Literature", "English", 1950),
            ("book-23", "The Alchemist", "Paulo Coelho", "978-0062315007", "Literature", "English", 2014),
            ("book-24", "بين القصرين", "نجيب محفوظ", "978-9770915295", "Literature", "Arabic", 2006),
            ("book-25", "الأيام", "طه حسين", "978-9770917213", "Literature", "Arabic", 2007),
            ("book-26", "موسم الهجرة إلى الشمال", "الطيب صالح", "978-9953451121", "Literature", "Arabic", 2005),

            // Business (5)
            ("book-27", "The Lean Startup", "Eric Ries", "978-0307887894", "Business", "English", 2011),
            ("book-28", "Zero to One", "Peter Thiel", "978-0804139298", "Business", "English", 2014),
            ("book-29", "Thinking, Fast and Slow", "Daniel Kahneman", "978-0374533557", "Business", "English", 2013),
            ("book-30", "The Hard Thing About Hard Things", "Ben Horowitz", "978-0062273208", "Business", "English", 2014),
            ("book-31", "الأب الغني والأب الفقير", "روبرت كيوساكي", "978-9960542188", "Business", "Arabic", 2017),

            // Self-Development (5)
            ("book-32", "Atomic Habits", "James Clear", "978-0735211292", "Self-Development", "English", 2018),
            ("book-33", "The 7 Habits of Highly Effective People", "Stephen R. Covey", "978-1471195204", "Self-Development", "English", 2020),
            ("book-34", "Deep Work", "Cal Newport", "978-1455586691", "Self-Development", "English", 2016),
            ("book-35", "Mindset: The New Psychology of Success", "Carol S. Dweck", "978-0345472328", "Self-Development", "English", 2007),
            ("book-36", "العادات الذرية", "جيمس كلير", "978-9948347613", "Self-Development", "Arabic", 2020),

            // Philosophy (5)
            ("book-37", "Meditations", "Marcus Aurelius", "978-0140449334", "Philosophy", "English", 2006),
            ("book-38", "The Republic", "Plato", "978-0140440485", "Philosophy", "English", 2007),
            ("book-39", "Metaphysics", "Aristotle", "978-1888009033", "Philosophy", "English", 2002),
            ("book-40", "تهافت الفلاسفة", "أبو حامد الغزالي", "978-9770268452", "Philosophy", "Arabic", 2008),
            ("book-41", "عالم صوفي", "جوستاين غاردر", "978-9953685144", "Philosophy", "Arabic", 2012),
        };

        var byIsbn = existingBooks.ToDictionary(b => b.Isbn, StringComparer.OrdinalIgnoreCase);
        var changed = false;

        foreach (var item in seedBooks)
        {
            var coverPath = $"/images/covers/{item.Slug}.svg";
            if (byIsbn.TryGetValue(item.Isbn, out var existing))
            {
                if (string.IsNullOrWhiteSpace(existing.CoverImageUrl))
                {
                    existing.CoverImageUrl = coverPath;
                    changed = true;
                }
            }
            else
            {
                db.Books.Add(new Book
                {
                    Id = Guid.NewGuid(),
                    Title = item.Title,
                    Author = item.Author,
                    Isbn = item.Isbn,
                    Category = item.Category,
                    Language = item.Language,
                    Year = item.Year,
                    Status = BookStatus.Available,
                    CoverImageUrl = coverPath
                });
                changed = true;
            }
        }

        if (changed)
        {
            await db.SaveChangesAsync(ct);
        }
    }
}
