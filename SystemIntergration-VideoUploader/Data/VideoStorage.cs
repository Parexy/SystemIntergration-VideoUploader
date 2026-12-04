using System.Text.Json;

namespace SystemIntergration_VideoUploader.Data;

public class VideoStorage
{
    private readonly string _metadataPath;

    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        WriteIndented = true
    };

    public VideoStorage(IWebHostEnvironment environment)
    {
        var storagePath = Path.Combine(
            environment.ContentRootPath,
            "Storage");

        _metadataPath = Path.Combine(storagePath, "metadata");

        Directory.CreateDirectory(_metadataPath);
    }

    public async Task SaveAsync(
        Video video,
        ProcessingJob job,
        CancellationToken cancellationToken)
    {
        var metadata = new VideoUploadMetadata(video, job);
        var finalPath = Path.Combine(_metadataPath, $"{video.Id}.json");
        var temporaryPath = Path.Combine(_metadataPath, $"{video.Id}.tmp");

        try
        {
            await using (var stream = new FileStream(
                temporaryPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None))
            {
                await JsonSerializer.SerializeAsync(
                    stream, metadata, _jsonOptions, cancellationToken);
            }

            File.Move(temporaryPath, finalPath);
        }
        catch
        {
            File.Delete(temporaryPath);
            throw;
        }
    }

    private record VideoUploadMetadata(
        Video Video,
        ProcessingJob ProcessingJob);
}