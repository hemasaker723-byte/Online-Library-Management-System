using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace OLMS.Api.Modules.Catalog;

[ApiController]
[Route("api/books")]
public sealed class CatalogController : ControllerBase
{
    private readonly ICatalogService _catalogService;

    public CatalogController(ICatalogService catalogService)
    {
        _catalogService = catalogService;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Search(
        [FromQuery] string? q,
        [FromQuery] string? category,
        [FromQuery] string? language,
        [FromQuery] int? year,
        [FromQuery] string? availability,
        CancellationToken ct)
    {
        var results = await _catalogService.SearchBooksAsync(
            new BookQueryParams(q, category, language, year, availability), ct);
        return Ok(results);
    }

    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var book = await _catalogService.GetBookByIdAsync(id, ct);
        if (book is null)
            return NotFound(new { ok = false, reason = "Book not found." });
        return Ok(book);
    }

    [HttpPost]
    [Authorize(Roles = "librarian")]
    public async Task<IActionResult> Create([FromBody] CreateBookRequest request, CancellationToken ct)
    {
        var result = await _catalogService.AddBookAsync(request, ct);
        if (!result.Ok)
            return StatusCode(result.StatusCode, new { ok = false, reason = result.Reason });

        return CreatedAtAction(nameof(GetById), new { id = result.Data!.Id }, new { ok = true, data = result.Data, message = result.Message });
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "librarian")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateBookRequest request, CancellationToken ct)
    {
        var result = await _catalogService.UpdateBookAsync(id, request, ct);
        if (!result.Ok)
            return StatusCode(result.StatusCode, new { ok = false, reason = result.Reason });

        return Ok(new { ok = true, data = result.Data, message = result.Message });
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "librarian")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var result = await _catalogService.DeleteBookAsync(id, ct);
        if (!result.Ok)
            return StatusCode(result.StatusCode, new { ok = false, reason = result.Reason });

        return Ok(new { ok = true, message = result.Message });
    }
}
