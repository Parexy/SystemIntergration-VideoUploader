public class ProcessingJob
{
    public Guid Id { get; set; }

    public Guid VideoId { get; set; }

    public string Status { get; set; } = "Queued";

    public int Progress { get; set; }

    public int Attempts { get; set; }

    public string? CurrentStep { get; set; }

    public string? ErrorMessage { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? CompletedAt { get; set; }
}
