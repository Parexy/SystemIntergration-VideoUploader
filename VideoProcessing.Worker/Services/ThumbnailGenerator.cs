using System.Diagnostics;

namespace VideoProcessing.Worker.Services;

public sealed class ThumbnailGenerator(
    ILogger<ThumbnailGenerator> logger)
{
    public async Task GenerateAsync(
        string videoPath,
        string outputPath,
        CancellationToken cancellationToken)
    {
        if (!File.Exists(videoPath))
        {
            throw new FileNotFoundException(
                "Video file was not found.",
                videoPath);
        }

        var outputDirectory = Path.GetDirectoryName(outputPath);

        if (!string.IsNullOrWhiteSpace(outputDirectory))
        {
            Directory.CreateDirectory(outputDirectory);
        }

        var temporaryPath = Path.Combine(
            outputDirectory ?? ".",
            $"{Path.GetFileNameWithoutExtension(outputPath)}.tmp.jpg");

        if (File.Exists(temporaryPath))
        {
            File.Delete(temporaryPath);
        }

        var startInfo = new ProcessStartInfo
        {
            FileName = "ffmpeg",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        // Seek to one second into the video.
        startInfo.ArgumentList.Add("-ss");
        startInfo.ArgumentList.Add("00:00:01");

        startInfo.ArgumentList.Add("-i");
        startInfo.ArgumentList.Add(videoPath);

        // Generate exactly one thumbnail.
        startInfo.ArgumentList.Add("-frames:v");
        startInfo.ArgumentList.Add("1");

        // Resize while preserving aspect ratio.
        startInfo.ArgumentList.Add("-vf");
        startInfo.ArgumentList.Add("scale=640:-2");

        startInfo.ArgumentList.Add("-q:v");
        startInfo.ArgumentList.Add("2");

        startInfo.ArgumentList.Add("-y");
        startInfo.ArgumentList.Add(temporaryPath);

        using var process = new Process
        {
            StartInfo = startInfo
        };

        try
        {
            logger.LogInformation(
                "Generating thumbnail for {VideoPath}",
                videoPath);

            process.Start();

            var outputTask = process.StandardOutput.ReadToEndAsync();
            var errorTask = process.StandardError.ReadToEndAsync();

            await process.WaitForExitAsync(cancellationToken);

            var error = await errorTask;
            await outputTask;

            if (process.ExitCode != 0)
            {
                throw new InvalidOperationException(
                    $"FFmpeg thumbnail generation failed: {error}");
            }

            if (!File.Exists(temporaryPath))
            {
                throw new InvalidOperationException(
                    "FFmpeg did not produce a thumbnail.");
            }

            File.Move(temporaryPath, outputPath, overwrite: true);

            logger.LogInformation(
                "Thumbnail generated successfully: {OutputPath}",
                outputPath);
        }
        catch
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }

            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }

            throw;
        }
    }
}