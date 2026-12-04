namespace VideoProcessing.Worker.Models;

public class VideoMetadata
{
    public string? FileName { get; set; }

    public string? Format { get; set; }

    public double? Duration { get; set; }

    public long? FileSize { get; set; }

    public long? Bitrate { get; set; }

    public string? VideoCodec { get; set; }

    public int? Width { get; set; }

    public int? Height { get; set; }

    public string? FrameRate { get; set; }

    public string? AudioCodec { get; set; }
}
