using Microsoft.AspNetCore.Http;

namespace SystemIntergration_VideoUploader.Services;

public interface IVideoUploadService
{
    Task<VideoUploadResponse> UploadAsync(
        IFormFile file,
        CancellationToken cancellationToken);
}
