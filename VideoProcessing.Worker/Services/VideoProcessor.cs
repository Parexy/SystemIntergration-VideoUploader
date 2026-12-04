using System.Text.Json;

namespace VideoProcessing.Worker.Services;

public sealed class VideoProcessor(
    MetadataExtractor metadataExtractor,
    ThumbnailGenerator thumbnailGenerator,
    IConfiguration configuration,
    ILogger<VideoProcessor> logger)
{
    public async Task ProcessAsync(
        Guid jobId,
        Guid videoId,
        CancellationToken cancellationToken)
    {
        var storageRoot = configuration["StorageRoot"] ?? "/data";

        // Temp
        var videoPath = Path.Combine(
            storageRoot,
            "videos",
            $"{videoId}.mp4");

        if (!File.Exists(videoPath))
        {
            throw new FileNotFoundException(
                $"Video {videoId} was not found.",
                videoPath);
        }

        var metadataDirectory = Directory.CreateDirectory(
            Path.Combine(storageRoot, "processed-metadata"));

        var thumbnailDirectory = Directory.CreateDirectory(
            Path.Combine(storageRoot, "thumbnails"));

        logger.LogInformation(
            "Starting processing for JobId={JobId}, VideoId={VideoId}",
            jobId,
            videoId);

        // Metadata
        var metadata = await metadataExtractor.ExtractAsync(
            videoPath,
            cancellationToken);

        // Thumbnail
        await thumbnailGenerator.GenerateAsync(
            videoPath,
            Path.Combine(thumbnailDirectory.FullName, $"{videoId}.jpg"),
            cancellationToken);

        var metadataPath = Path.Combine(
            metadataDirectory.FullName,
            $"{videoId}.json");

        var temporaryPath = metadataPath + ".tmp";

        var json = JsonSerializer.Serialize(
            metadata,
            new JsonSerializerOptions { WriteIndented = true });

        await File.WriteAllTextAsync(
            temporaryPath,
            json,
            cancellationToken);

        File.Move(temporaryPath, metadataPath, overwrite: true);

        logger.LogInformation(
            "Finished processing JobId={JobId}, VideoId={VideoId}",
            jobId,
            videoId);
    }
}