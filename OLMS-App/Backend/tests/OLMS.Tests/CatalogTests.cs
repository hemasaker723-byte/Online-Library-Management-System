using Microsoft.EntityFrameworkCore;
using OLMS.Api.Modules.Borrowing;
using OLMS.Api.Modules.Catalog;
using OLMS.Tests.TestHelpers;
using Xunit;

namespace OLMS.Tests;

public sealed class CatalogTests
{
    [Fact]
    public async Task SearchBooks_FiltersByQueryCategoryAndAvailability()
    {
        await using var db = await TestDbFactory.CreateSeededContextAsync();
        var service = new CatalogService(db);

        var results = await service.SearchBooksAsync(new BookQueryParams("Clean", "Computer Science", "English", 2017, "Available"));

        Assert.Single(results);
        Assert.Equal("Clean Architecture", results[0].Title);
    }

    [Fact]
    public async Task AddBook_RefusesDuplicateIsbn()
    {
        await using var db = await TestDbFactory.CreateSeededContextAsync();
        var service = new CatalogService(db);

        var dup = await service.AddBookAsync(new CreateBookRequest
        {
            Title = "Duplicate Copy",
            Author = "Author",
            Isbn = "978-0134494166",
            Category = "Computer Science",
            Language = "English",
            Year = 2020
        });

        Assert.False(dup.Ok);
        Assert.Equal(409, dup.StatusCode);
    }

    [Fact]
    public async Task DeleteBook_RefusesWhenBookIsBorrowed()
    {
        await using var db = await TestDbFactory.CreateSeededContextAsync();
        var catalog = new CatalogService(db);
        var borrowing = new BorrowingService(db);

        var book = await db.Books.FirstAsync();
        var member = await db.Users.FirstAsync(u => u.UniversityId == "20230001");

        var issue = await borrowing.IssueBookAsync(new IssueBookRequest { BookId = book.Id, MemberId = member.Id });
        Assert.True(issue.Ok);

        var delete = await catalog.DeleteBookAsync(book.Id);
        Assert.False(delete.Ok);
        Assert.Equal(409, delete.StatusCode);
    }
}
