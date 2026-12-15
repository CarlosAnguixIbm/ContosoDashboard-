namespace ContosoDashboard.Models;

public sealed class DocumentTask
{
    public int DocumentId { get; set; }
    public int TaskId { get; set; }

    public Document Document { get; set; } = null!;
    public TaskItem Task { get; set; } = null!;
}
