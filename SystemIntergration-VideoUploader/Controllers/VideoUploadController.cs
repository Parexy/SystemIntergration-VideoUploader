using Microsoft.AspNetCore.Mvc;
using SystemIntergration_VideoUploader.Services;

namespace SystemIntergration_VideoUploader.Controllers;

[ApiController]
[Route("api/videos")]
public class VideosController(IVideoUploadService uploadService) : ControllerBase
{
    private readonly string _uploadPath = "uploads";

    [HttpPost("upload")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(100 * 1024 * 1024)]
    public async Task<IActionResult> Upload(
        IFormFile file,
        CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
            return BadRequest("No file provided.");

        if (!string.Equals(
                Path.GetExtension(file.FileName),
                ".mp4",
                StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest("Only MP4 files are supported.");
        }

        var result = await uploadService.UploadAsync(file, cancellationToken);
        return Accepted(result);
    }
}