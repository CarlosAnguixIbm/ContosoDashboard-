using System.ComponentModel.DataAnnotations;

namespace ContosoDashboard.Models;

public sealed class Document
{
    public int DocumentId { get; set; }

    [Required, MaxLength(255)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string? Description { get; set; }

    [Required, MaxLength(100)]
    public string Category { get; set; } = string.Empty;

    [Required, MaxLength(255)]
    public string OriginalFileName { get; set; } = string.Empty;

    [Required, MaxLength(512)]
    public string StorageKey { get; set; } = string.Empty;

    [Required, MaxLength(255)]
    public string ContentType { get; set; } = string.Empty;

    [Required, MaxLength(255)]
    public string DetectedContentType { get; set; } = string.Empty;

    [Required, MaxLength(10)]
    public string FileExtension { get; set; } = string.Empty;

    public long SizeBytes { get; set; }
    public int UploadedByUserId { get; set; }
    public DateTime UploadedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public int? ProjectId { get; set; }
    public DocumentScanStatus ScanStatus { get; set; }
    public int ScanAttemptCount { get; set; }
    public DateTime? NextScanAttemptAtUtc { get; set; }

    [MaxLength(500)]
    public string? LastScanError { get; set; }

    public User UploadedByUser { get; set; } = null!;
    public Project? Project { get; set; }
    public ICollection<DocumentTag> Tags { get; set; } = new List<DocumentTag>();
    public ICollection<DocumentTask> DocumentTasks { get; set; } = new List<DocumentTask>();
    public ICollection<DocumentShare> Shares { get; set; } = new List<DocumentShare>();
    public ICollection<DocumentActivity> Activities { get; set; } = new List<DocumentActivity>();
}

public enum DocumentScanStatus
{
    PendingScan,
    Scanning,
    Passed
}
