using Microsoft.EntityFrameworkCore;
using OLMS.Api.Common.Models;
using OLMS.Api.Data;
using OLMS.Api.Domain.Entities;
using OLMS.Api.Domain.Enums;

namespace OLMS.Api.Modules.Catalog;

public sealed class CatalogService : ICatalogService
{
    private readonly OlmsDbContext _db;

    public CatalogService(OlmsDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<BookDto>> SearchBooksAsync(BookQueryParams query, CancellationToken ct = default)
    {
        var books = _db.Books.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Q))
        {
            var term = query.Q.Trim().ToLower();
            books = books.Where(b =>
                b.Title.ToLower().Contains(term) ||
                b.Author.ToLower().Contains(term) ||
                b.Isbn.ToLower().Contains(term) ||
                b.Category.ToLower().Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(query.Category))
        {
            var category = query.Category.Trim().ToLower();
            books = books.Where(b => b.Category.ToLower() == category);
        }

        if (!string.IsNullOrWhiteSpace(query.Language))
        {
            var language = query.Language.Trim().ToLower();
            books = books.Where(b => b.Language.ToLower() == language);
        }

        if (query.Year.HasValue)
        {
            books = books.Where(b => b.Year == query.Year.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Availability) &&
            Enum.TryParse<BookStatus>(query.Availability.Trim(), ignoreCase: true, out var status))
        {
            books = books.Where(b => b.Status == status);
        }

        return await books
            .OrderBy(b => b.Title)
            .Select(b => ToDto(b))
            .ToListAsync(ct);
    }

    public async Task<BookDto?> GetBookByIdAsync(Guid id, CancellationToken ct = default)
    {
        var book = await _db.Books.AsNoTracking().FirstOrDefaultAsync(b => b.Id == id, ct);
        return book is null ? null : ToDto(book);
    }

    public async Task<ServiceResult<BookDto>> AddBookAsync(CreateBookRequest request, CancellationToken ct = default)
    {
        var isbn = request.Isbn.Trim();
        var exists = await _db.Books.AnyAsync(b => b.Isbn == isbn, ct);
        if (exists)
            return ServiceResult<BookDto>.Failure("A book with this ISBN already exists.", StatusCodes.Status409Conflict);

        if (!LibraryCategories.IsValid(request.Category))
            return ServiceResult<BookDto>.Failure(
                $"Invalid category. Allowed categories: {string.Join(", ", LibraryCategories.All)}.",
                StatusCodes.Status400BadRequest);

        var book = new Book
        {
            Id = Guid.NewGuid(),
            Title = request.Title.Trim(),
            Author = request.Author.Trim(),
            Isbn = isbn,
            Category = LibraryCategories.Normalize(request.Category),
            Language = request.Language.Trim(),
            Year = request.Year,
            Status = BookStatus.Available,
            CoverImageUrl = string.IsNullOrWhiteSpace(request.CoverImageUrl) ? null : request.CoverImageUrl.Trim()
        };

        _db.Books.Add(book);
        await _db.SaveChangesAsync(ct);

        return ServiceResult<BookDto>.Success(ToDto(book), "Book added to catalog.", StatusCodes.Status201Created);
    }

    public async Task<ServiceResult<BookDto>> UpdateBookAsync(Guid id, UpdateBookRequest request, CancellationToken ct = default)
    {
        var book = await _db.Books.FirstOrDefaultAsync(b => b.Id == id, ct);
        if (book is null)
            return ServiceResult<BookDto>.Failure("Book not found.", StatusCodes.Status404NotFound);

        var isbn = request.Isbn.Trim();
        var duplicateIsbn = await _db.Books.AnyAsync(b => b.Isbn == isbn && b.Id != id, ct);
        if (duplicateIsbn)
            return ServiceResult<BookDto>.Failure("Another book with this ISBN already exists.", StatusCodes.Status409Conflict);

        if (!LibraryCategories.IsValid(request.Category))
            return ServiceResult<BookDto>.Failure(
                $"Invalid category. Allowed categories: {string.Join(", ", LibraryCategories.All)}.",
                StatusCodes.Status400BadRequest);

        book.Title = request.Title.Trim();
        book.Author = request.Author.Trim();
        book.Isbn = isbn;
        book.Category = LibraryCategories.Normalize(request.Category);
        book.Language = request.Language.Trim();
        book.Year = request.Year;
        if (!string.IsNullOrWhiteSpace(request.CoverImageUrl))
        {
            book.CoverImageUrl = request.CoverImageUrl.Trim();
        }

        await _db.SaveChangesAsync(ct);
        return ServiceResult<BookDto>.Success(ToDto(book), "Book updated.");
    }

    public async Task<ServiceResult<bool>> DeleteBookAsync(Guid id, CancellationToken ct = default)
    {
        var book = await _db.Books.FirstOrDefaultAsync(b => b.Id == id, ct);
        if (book is null)
            return ServiceResult<bool>.Failure("Book not found.", StatusCodes.Status404NotFound);

        var hasActiveLoan = await _db.Loans.AnyAsync(l => l.BookId == id && l.ReturnDate == null, ct);
        var hasOpenReservation = await _db.Reservations.AnyAsync(
            r => r.BookId == id && (r.Status == ReservationStatus.Waiting || r.Status == ReservationStatus.Ready), ct);

        if (book.Status != BookStatus.Available || hasActiveLoan || hasOpenReservation)
        {
            return ServiceResult<bool>.Failure(
                "Cannot remove a book that is currently borrowed or reserved.",
                StatusCodes.Status409Conflict);
        }

        var hasHistory = await _db.Loans.AnyAsync(l => l.BookId == id, ct)
                         || await _db.Reservations.AnyAsync(r => r.BookId == id, ct);
        if (hasHistory)
        {
            return ServiceResult<bool>.Failure(
                "Cannot delete a book with existing loan or reservation history.",
                StatusCodes.Status409Conflict);
        }

        _db.Books.Remove(book);
        await _db.SaveChangesAsync(ct);
        return ServiceResult<bool>.Success(true, "Book removed from catalog.");
    }

    private static BookDto ToDto(Book b) => new(
        b.Id, b.Title, b.Author, b.Isbn, b.Category, b.Language, b.Year, b.Status.ToString(), b.CoverImageUrl);
}
