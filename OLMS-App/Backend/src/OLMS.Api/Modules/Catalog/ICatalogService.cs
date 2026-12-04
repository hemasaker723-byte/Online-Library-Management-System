using OLMS.Api.Common.Models;

namespace OLMS.Api.Modules.Catalog;

public interface ICatalogService
{
    Task<IReadOnlyList<BookDto>> SearchBooksAsync(BookQueryParams query, CancellationToken ct = default);
    Task<BookDto?> GetBookByIdAsync(Guid id, CancellationToken ct = default);
    Task<ServiceResult<BookDto>> AddBookAsync(CreateBookRequest request, CancellationToken ct = default);
    Task<ServiceResult<BookDto>> UpdateBookAsync(Guid id, UpdateBookRequest request, CancellationToken ct = default);
    Task<ServiceResult<bool>> DeleteBookAsync(Guid id, CancellationToken ct = default);
}
