using System.ComponentModel.DataAnnotations;

namespace OLMS.Api.Modules.Catalog;

public static class LibraryCategories
{
    public static readonly string[] All =
    {
        "Programming",
        "History",
        "Religion",
        "Science",
        "Literature",
        "Business",
        "Self-Development",
        "Philosophy"
    };

    public static bool IsValid(string? category) =>
        !string.IsNullOrWhiteSpace(category) &&
        All.Contains(category.Trim(), StringComparer.OrdinalIgnoreCase);

    public static string Normalize(string category) =>
        All.FirstOrDefault(c => c.Equals(category.Trim(), StringComparison.OrdinalIgnoreCase))
        ?? "Programming";
}

public sealed record BookDto(
    Guid Id,
    string Title,
    string Author,
    string Isbn,
    string Category,
    string Language,
    int Year,
    string Status,
    string? CoverImageUrl
);

public sealed record BookQueryParams(
    string? Q,
    string? Category,
    string? Language,
    int? Year,
    string? Availability
);

public sealed class CreateBookRequest
{
    [Required, StringLength(250, MinimumLength = 1)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(200, MinimumLength = 1)]
    public string Author { get; set; } = string.Empty;

    [Required, StringLength(32, MinimumLength = 3)]
    public string Isbn { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 1)]
    public string Category { get; set; } = string.Empty;

    [Required, StringLength(60, MinimumLength = 1)]
    public string Language { get; set; } = string.Empty;

    [Range(1450, 2100)]
    public int Year { get; set; }

    [StringLength(500)]
    public string? CoverImageUrl { get; set; }
}

public sealed class UpdateBookRequest
{
    [Required, StringLength(250, MinimumLength = 1)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(200, MinimumLength = 1)]
    public string Author { get; set; } = string.Empty;

    [Required, StringLength(32, MinimumLength = 3)]
    public string Isbn { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 1)]
    public string Category { get; set; } = string.Empty;

    [Required, StringLength(60, MinimumLength = 1)]
    public string Language { get; set; } = string.Empty;

    [Range(1450, 2100)]
    public int Year { get; set; }

    [StringLength(500)]
    public string? CoverImageUrl { get; set; }
}
