using System.Diagnostics;
using System.Text.Json;
using VideoProcessing.Worker.Models;

namespace VideoProcessing.Worker.Services;

public class MetadataExtractor
{
    private readonly ILogger<MetadataExtractor> _logger;

    public MetadataExtractor(ILogger<MetadataExtractor> logger)
    {
        _logger = logger;
    }

    public async Task<VideoMetadata> ExtractAsync(
        string videoPath,
        CancellationToken cancellationToken = default)
    {
        if (!File.Exists(videoPath))
        {
            throw new FileNotFoundException(
                "Video file was not found.",
                videoPath);
        }

        var startInfo = new ProcessStartInfo
        {
            FileName = "ffprobe",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        startInfo.ArgumentList.Add("-v");
        startInfo.ArgumentList.Add("error");
        startInfo.ArgumentList.Add("-show_format");
        startInfo.ArgumentList.Add("-show_streams");
        startInfo.ArgumentList.Add("-of");
        startInfo.ArgumentList.Add("json");
        startInfo.ArgumentList.Add(videoPath);

        using var process = new Process
        {
            StartInfo = startInfo
        };

        _logger.LogInformation(
            "Extracting metadata from {VideoPath}",
            videoPath);

        process.Start();

        var outputTask = process.StandardOutput.ReadToEndAsync(
            cancellationToken);

        var errorTask = process.StandardError.ReadToEndAsync(
            cancellationToken);

        await process.WaitForExitAsync(cancellationToken);

        var output = await outputTask;
        var error = await errorTask;

        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException(
                $"FFprobe failed: {error}");
        }

        using var document = JsonDocument.Parse(output);

        var root = document.RootElement;

        var format = root.GetProperty("format");

        var streams = root.GetProperty("streams");

        var videoStream = streams.EnumerateArray()
            .FirstOrDefault(stream =>
                stream.TryGetProperty("codec_type", out var type) &&
                type.GetString() == "video");

        if (videoStream.ValueKind == JsonValueKind.Undefined)
        {
            throw new InvalidOperationException(
                "No video stream was found.");
        }

        var audioStream = streams.EnumerateArray()
            .FirstOrDefault(stream =>
                stream.TryGetProperty("codec_type", out var type) &&
                type.GetString() == "audio");

        var metadata = new VideoMetadata
        {
            FileName = Path.GetFileName(videoPath),

            Format = GetString(format, "format_name"),

            Duration = GetDouble(format, "duration"),

            FileSize = GetLong(format, "size"),

            Bitrate = GetLong(format, "bit_rate"),

            VideoCodec = GetString(videoStream, "codec_name"),

            Width = GetInt(videoStream, "width"),

            Height = GetInt(videoStream, "height"),

            FrameRate = GetString(videoStream, "r_frame_rate"),

            AudioCodec = audioStream.ValueKind != JsonValueKind.Undefined
                ? GetString(audioStream, "codec_name")
                : null
        };

        _logger.LogInformation(
            "Metadata extracted for {FileName}: {Width}x{Height}, {Duration}s",
            metadata.FileName,
            metadata.Width,
            metadata.Height,
            metadata.Duration);

        return metadata;
    }

    private static string? GetString(
        JsonElement element,
        string property)
    {
        return element.TryGetProperty(property, out var value)
            ? value.ToString()
            : null;
    }

    private static double? GetDouble(
        JsonElement element,
        string property)
    {
        return double.TryParse(
            GetString(element, property),
            System.Globalization.CultureInfo.InvariantCulture,
            out var result)
                ? result
                : null;
    }

    private static long? GetLong(
        JsonElement element,
        string property)
    {
        return long.TryParse(
            GetString(element, property),
            out var result)
                ? result
                : null;
    }

    private static int? GetInt(
        JsonElement element,
        string property)
    {
        return int.TryParse(
            GetString(element, property),
            out var result)
                ? result
                : null;
    }
}
