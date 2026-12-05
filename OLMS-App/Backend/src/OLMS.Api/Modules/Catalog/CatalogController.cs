using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace OLMS.Api.Modules.Catalog;

[ApiController]
[Route("api/books")]
public sealed class CatalogController : ControllerBase
{
    private const long MaxCoverBytes = 2 * 1024 * 1024; // 2 MB
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp"
    };
    private static readonly HashSet<string> AllowedContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg", "image/jpg", "image/png", "image/webp"
    };

    private readonly ICatalogService _catalogService;
    private readonly IWebHostEnvironment _env;

    public CatalogController(ICatalogService catalogService, IWebHostEnvironment env)
    {
        _catalogService = catalogService;
        _env = env;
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

    [HttpPost("upload-cover")]
    [Authorize(Roles = "librarian")]
    [RequestSizeLimit(MaxCoverBytes + 65536)]
    public async Task<IActionResult> UploadCover(CancellationToken ct)
    {
        if (!Request.HasFormContentType)
            return BadRequest(new { ok = false, reason = "Multipart form data is required." });

        var form = await Request.ReadFormAsync(ct);
        var file = form.Files.GetFile("file") ?? form.Files.FirstOrDefault();
        if (file is null || file.Length == 0)
            return BadRequest(new { ok = false, reason = "Please select an image file." });

        if (file.Length > MaxCoverBytes)
            return BadRequest(new { ok = false, reason = "Image size must not exceed 2 MB." });

        var ext = Path.GetExtension(file.FileName);
        if (string.IsNullOrWhiteSpace(ext) || !AllowedExtensions.Contains(ext))
            return BadRequest(new { ok = false, reason = "Only JPG, PNG, and WEBP images are allowed." });

        if (!AllowedContentTypes.Contains(file.ContentType))
            return BadRequest(new { ok = false, reason = "Invalid image content type. Use JPG, PNG, or WEBP." });

        var header = new byte[12];
        await using (var stream = file.OpenReadStream())
        {
            var read = await stream.ReadAsync(header.AsMemory(0, header.Length), ct);
            if (!IsValidImageSignature(header, read))
                return BadRequest(new { ok = false, reason = "File content is not a valid JPG, PNG, or WEBP image." });
        }

        var safeExt = ext.ToLowerInvariant() == ".jpeg" ? ".jpg" : ext.ToLowerInvariant();
        var fileName = $"{Guid.NewGuid():N}{safeExt}";
        var webRoot = string.IsNullOrWhiteSpace(_env.WebRootPath)
            ? Path.Combine(_env.ContentRootPath, "wwwroot")
            : _env.WebRootPath;
        var uploadsDir = Path.Combine(webRoot, "uploads", "covers");
        Directory.CreateDirectory(uploadsDir);

        var filePath = Path.Combine(uploadsDir, fileName);
        await using (var target = System.IO.File.Create(filePath))
        {
            await file.CopyToAsync(target, ct);
        }

        var publicUrl = $"/uploads/covers/{fileName}";
        return Ok(new { ok = true, data = new { url = publicUrl }, message = "Cover image uploaded." });
    }

    private static bool IsValidImageSignature(byte[] b, int len)
    {
        if (len >= 3 && b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF) return true; // JPEG
        if (len >= 8 && b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47) return true; // PNG
        if (len >= 12 && b[0] == 0x52 && b[1] == 0x49 && b[2] == 0x46 && b[3] == 0x46 &&
            b[8] == 0x57 && b[9] == 0x45 && b[10] == 0x42 && b[11] == 0x50) return true; // WEBP
        return false;
    }
}
