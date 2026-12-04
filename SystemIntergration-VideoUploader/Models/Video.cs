public class Video
{
    public Guid Id { get; set; }

    public string OriginalFileName { get; set; } = "";

    public string FilePath { get; set; } = "";

    public long FileSize { get; set; }

    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
}
