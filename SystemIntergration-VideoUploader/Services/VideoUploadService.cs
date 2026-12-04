using SystemIntergration_VideoUploader.Data;

namespace SystemIntergration_VideoUploader.Services;

public class VideoUploadService : IVideoUploadService
{
    private readonly VideoStorage _storage;

    public VideoUploadService(
        VideoStorage storage)
    {
        _storage = storage;
    }

    public async Task<VideoUploadResponse> UploadAsync(
        IFormFile file,
        CancellationToken cancellationToken)
    {
        var videoId = Guid.NewGuid();
        var jobId = Guid.NewGuid();

        var storagePath = Path.Combine(Directory.GetCurrentDirectory(), "Storage");

        var uploadPath = Path.Combine(storagePath, "uploads");

        Directory.CreateDirectory(uploadPath);

        var fileName = $"{videoId}.mp4";
        var filePath = Path.Combine(uploadPath, fileName);

        try
        {
            // Save original video
            await using (var stream = new FileStream(
                filePath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None))
            {
                await file.CopyToAsync(stream, cancellationToken);
            }

            // Create video record
            var video = new Video
            {
                Id = videoId,
                OriginalFileName = Path.GetFileName(file.FileName),
                FilePath = filePath,
                FileSize = file.Length
            };

            // Create processing job record
            var job = new ProcessingJob
            {
                Id = jobId,
                VideoId = videoId,
                Status = "Queued",
                Progress = 0
            };

            // Save metadata as JSON
            await _storage.SaveAsync(
                video,
                job,
                cancellationToken);

            return new VideoUploadResponse(
                videoId,
                jobId,
                "Queued");
        }
        catch
        {
            if (File.Exists(filePath))
            {
                File.Delete(filePath);
            }

            throw;
        }
    }
}
