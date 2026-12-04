using Microsoft.EntityFrameworkCore;
using OLMS.Api.Domain.Enums;
using OLMS.Api.Modules.Borrowing;
using OLMS.Api.Modules.Fines;
using OLMS.Tests.TestHelpers;
using Xunit;

namespace OLMS.Tests;

public sealed class FineCalculationTests
{
    [Fact]
    public async Task DailyJob_IsIdempotent_CatchesUpMissedDays_AndStopsOnReturn()
    {
        await using var db = await TestDbFactory.CreateSeededContextAsync();
        var borrowing = new BorrowingService(db);
        var fines = new FineService(db);

        var book = await db.Books.FirstAsync();
        var member = await db.Users.FirstAsync(u => u.UniversityId == "20230001");

        var issueDate = new DateOnly(2026, 11, 1);
        var issue = await borrowing.IssueBookAsync(new IssueBookRequest { BookId = book.Id, MemberId = member.Id }, issueDate);
        Assert.True(issue.Ok);
        // Undergraduate: 14 days loan period -> due 2026-11-15, fine rate = 2.00/day

        // Run job on day 1 overdue (2026-11-16) TWICE -> NFR-7: 0 duplicate fines
        var run1 = await fines.RunDailyOverdueJobAsync(new DateOnly(2026, 11, 16));
        var run2 = await fines.RunDailyOverdueJobAsync(new DateOnly(2026, 11, 16));

        Assert.Equal(1, run1.FinesCreated);
        Assert.Equal(0, run2.FinesCreated);
        Assert.Equal(0, run2.FinesUpdated);

        var allFines = await db.Fines.ToListAsync();
        Assert.Single(allFines);
        Assert.Equal(1, allFines[0].OverdueDays);
        Assert.Equal(2.00m, allFines[0].Amount);

        // Skip 3 days and run on 2026-11-20 (5 days overdue) -> NFR-8: 0 lost days
        var catchUp = await fines.RunDailyOverdueJobAsync(new DateOnly(2026, 11, 20));
        Assert.Equal(1, catchUp.FinesUpdated);
        var updatedFine = await db.Fines.FirstAsync();
        Assert.Equal(5, updatedFine.OverdueDays);
        Assert.Equal(10.00m, updatedFine.Amount);

        // Member with unpaid fine cannot borrow another book (BOR-2)
        var secondBook = await db.Books.Skip(1).FirstAsync();
        var blockedIssue = await borrowing.IssueBookAsync(
            new IssueBookRequest { BookId = secondBook.Id, MemberId = member.Id },
            new DateOnly(2026, 11, 20));
        Assert.False(blockedIssue.Ok);

        // Return book on 2026-11-20, then run job on 2026-11-25 -> FIN-5: fine stops growing
        await borrowing.ReturnBookAsync(issue.Data!.Id, new DateOnly(2026, 11, 20));
        await fines.RunDailyOverdueJobAsync(new DateOnly(2026, 11, 25));
        var frozenFine = await db.Fines.FirstAsync();
        Assert.Equal(5, frozenFine.OverdueDays);
        Assert.Equal(10.00m, frozenFine.Amount);

        // Librarian records payment (FIN-7)
        var paid = await fines.RecordPaymentAsync(frozenFine.Id, new DateOnly(2026, 11, 25));
        Assert.True(paid.Ok);
        Assert.Equal("Paid", paid.Data!.Status);
    }
}
