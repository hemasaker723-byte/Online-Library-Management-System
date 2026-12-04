using Microsoft.EntityFrameworkCore;
using OLMS.Api.Domain.Enums;
using OLMS.Api.Modules.Borrowing;
using OLMS.Api.Modules.Reservations;
using OLMS.Tests.TestHelpers;
using Xunit;

namespace OLMS.Tests;

public sealed class BorrowingTests
{
    [Fact]
    public async Task IssueReturnAndFifoReservationPromotion_WorksEndToEnd()
    {
        await using var db = await TestDbFactory.CreateSeededContextAsync();
        var borrowing = new BorrowingService(db);
        var reservations = new ReservationService(db);

        var book = await db.Books.FirstAsync();
        var member1 = await db.Users.FirstAsync(u => u.UniversityId == "20230001");
        var defaultType = await db.MembershipTypes.FirstAsync(m => m.IsDefault);

        // Add second member
        var member2 = new OLMS.Api.Domain.Entities.User
        {
            Id = Guid.NewGuid(),
            Name = "Omar Khaled",
            UniversityId = "20230002",
            PasswordHash = "hash",
            Role = UserRole.Member,
            MembershipTypeId = defaultType.Id,
            CreatedDate = new DateOnly(2026, 12, 1)
        };
        db.Users.Add(member2);
        await db.SaveChangesAsync();

        var day1 = new DateOnly(2026, 12, 1);
        var issue = await borrowing.IssueBookAsync(new IssueBookRequest { BookId = book.Id, MemberId = member1.Id }, day1);
        Assert.True(issue.Ok);
        Assert.Equal("2026-12-15", issue.Data!.DueDate);

        // Member 2 reserves borrowed book
        var reserve = await reservations.ReserveBookAsync(member2.Id, book.Id);
        Assert.True(reserve.Ok);
        Assert.Equal(1, reserve.Data!.QueuePosition);

        // Member 1 cannot renew while Member 2 is waiting (BOR-7)
        var renewRefused = await borrowing.RenewLoanAsync(issue.Data.Id, member1.Id, day1.AddDays(5));
        Assert.False(renewRefused.Ok);

        // Return book -> book becomes Ready and Member 2 receives Notification (RES-4, RES-5, NOT-3)
        var ret = await borrowing.ReturnBookAsync(issue.Data.Id, day1.AddDays(6));
        Assert.True(ret.Ok);

        var updatedBook = await db.Books.FirstAsync(b => b.Id == book.Id);
        Assert.Equal(BookStatus.Ready, updatedBook.Status);

        var notifications = await reservations.GetMemberNotificationsAsync(member2.Id);
        Assert.Single(notifications);
        Assert.False(notifications[0].Read);

        // Issuing Ready book to Member 1 must be refused (RES-4)
        var wrongIssue = await borrowing.IssueBookAsync(new IssueBookRequest { BookId = book.Id, MemberId = member1.Id }, day1.AddDays(7));
        Assert.False(wrongIssue.Ok);

        // Issuing Ready book to Member 2 succeeds and completes reservation (RES-6)
        var rightIssue = await borrowing.IssueBookAsync(new IssueBookRequest { BookId = book.Id, MemberId = member2.Id }, day1.AddDays(7));
        Assert.True(rightIssue.Ok);
        var resRecord = await db.Reservations.FirstAsync(r => r.MemberId == member2.Id);
        Assert.Equal(ReservationStatus.Completed, resRecord.Status);
    }
}
