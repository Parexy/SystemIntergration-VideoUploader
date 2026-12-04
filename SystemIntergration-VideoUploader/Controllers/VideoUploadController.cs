using Microsoft.AspNetCore.Mvc;

namespace SystemIntergration_VideoUploader.Controllers;

[ApiController]
[Route("api/videos")]
public class VideosController : ControllerBase
{
    private readonly string _uploadPath = "uploads";

    [HttpPost("upload")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(100 * 1024 * 1024)]
    public async Task<IActionResult> Upload(
        IFormFile file,
        CancellationToken cancellationToken)
    {
        if (file == null || file.Length == 0)
        {
            return BadRequest("No file provided.");
        }

        if (!string.Equals(
            Path.GetExtension(file.FileName),
            ".mp4",
            StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest("Only MP4 files are supported.");
        }

        Directory.CreateDirectory(_uploadPath);

        var fileName = $"{Guid.NewGuid()}.mp4";
        var filePath = Path.Combine(_uploadPath, fileName);

        await using var stream = new FileStream(
            filePath,
            FileMode.CreateNew,
            FileAccess.Write);

        await file.CopyToAsync(stream, cancellationToken);

        return Ok(new
        {
            message = "Video uploaded successfully.",
            fileName
        });
    }
}