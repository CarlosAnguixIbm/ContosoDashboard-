using System.ComponentModel.DataAnnotations;

namespace ContosoDashboard.Models;

public sealed class DocumentTag
{
    public int DocumentTagId { get; set; }
    public int DocumentId { get; set; }

    [Required, MaxLength(100)]
    public string Tag { get; set; } = string.Empty;

    public Document Document { get; set; } = null!;
}
