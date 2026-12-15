using System.ComponentModel.DataAnnotations;

namespace ContosoDashboard.Models;

public sealed class DocumentActivity
{
    public int DocumentActivityId { get; set; }
    public int? DocumentId { get; set; }
    public int DocumentReferenceId { get; set; }

    [Required, MaxLength(255)]
    public string DocumentTitleSnapshot { get; set; } = string.Empty;

    public int ActorUserId { get; set; }
    public DocumentActivityAction Action { get; set; }
    public DateTime OccurredAtUtc { get; set; }

    [MaxLength(1000)]
    public string? Details { get; set; }

    public Document? Document { get; set; }
    public User ActorUser { get; set; } = null!;
}

public enum DocumentActivityAction
{
    Uploaded,
    Downloaded,
    Previewed,
    Edited,
    Replaced,
    Deleted,
    Shared,
    ShareRemoved
}
