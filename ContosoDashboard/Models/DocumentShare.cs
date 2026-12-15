using System.ComponentModel.DataAnnotations;

namespace ContosoDashboard.Models;

public sealed class DocumentShare
{
    public int DocumentShareId { get; set; }
    public int DocumentId { get; set; }
    public int SharedByUserId { get; set; }
    public int? RecipientUserId { get; set; }

    [MaxLength(100)]
    public string? RecipientDepartment { get; set; }

    public DateTime SharedAtUtc { get; set; }

    public Document Document { get; set; } = null!;
    public User SharedByUser { get; set; } = null!;
    public User? RecipientUser { get; set; }
}
