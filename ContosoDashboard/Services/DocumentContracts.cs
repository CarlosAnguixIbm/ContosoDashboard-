using System.ComponentModel.DataAnnotations;
using ContosoDashboard.Models;

namespace ContosoDashboard.Services;

public sealed class DocumentUploadRequest
{
    [Required, MaxLength(255)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string? Description { get; set; }

    [Required]
    public string Category { get; set; } = string.Empty;

    public int? ProjectId { get; set; }
    public int? TaskId { get; set; }
    public IReadOnlyCollection<string> Tags { get; set; } = Array.Empty<string>();
    public required Stream Content { get; init; }
    public required string OriginalFileName { get; init; }
    public required string DeclaredContentType { get; init; }
    public required long SizeBytes { get; init; }
}

public sealed record DocumentUploadResult(
    int DocumentId,
    DocumentScanStatus ScanStatus,
    IReadOnlyDictionary<string, string[]>? Errors = null);

public sealed record DocumentListItem(
    int DocumentId,
    string Title,
    string Category,
    DateTime UploadedAtUtc,
    long SizeBytes,
    string? ProjectName,
    DocumentScanStatus ScanStatus);

public sealed record DocumentValidationResult(
    bool IsValid,
    string? DetectedContentType,
    string? Extension,
    IReadOnlyDictionary<string, string[]> Errors);

public static class DocumentCategories
{
    public static readonly IReadOnlyList<string> All =
        new[] { "Project Documents", "Team Resources", "Personal Files", "Reports", "Presentations", "Other" };
}
