using System.Text.Json;
using RabbitMQ.Client;

namespace VideoQueue.Publisher;

public sealed class QueuePublisher(
    IConfiguration configuration,
    ILogger<QueuePublisher> logger) : BackgroundService
{
    private const string QueueName = "video.processing";

    private sealed record UploadManifest(ManifestJob? ProcessingJob);
    private sealed record ManifestJob(Guid Id, Guid VideoId);

    private sealed record VideoProcessingRequested(Guid JobId, Guid VideoId);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var storageRoot = configuration["StorageRoot"] ?? "/data";

        var metadataDirectory = Directory.CreateDirectory(
            Path.Combine(storageRoot, "metadata"));

        var publishedDirectory = Directory.CreateDirectory(
            Path.Combine(storageRoot, "published"));

        var factory = new ConnectionFactory
        {
            HostName = configuration["RabbitHost"] ?? "rabbitmq",
            UserName = configuration["RabbitUser"] ?? "video",
            Password = configuration["RabbitPassword"]
                ?? throw new InvalidOperationException("RabbitPassword is missing.")
        };

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var connection =
                    await factory.CreateConnectionAsync(stoppingToken);

                var channelOptions = new CreateChannelOptions(
                    publisherConfirmationsEnabled: true,
                    publisherConfirmationTrackingEnabled: true);

                await using var channel =
                    await connection.CreateChannelAsync(channelOptions, stoppingToken);

                await channel.QueueDeclareAsync(
                    queue: QueueName,
                    durable: true,
                    exclusive: false,
                    autoDelete: false,
                    arguments: new Dictionary<string, object?>
                    {
                        ["x-queue-type"] = "classic"
                    },
                    cancellationToken: stoppingToken);

                logger.LogInformation("Queue {QueueName} is ready", QueueName);

                while (channel.IsOpen && !stoppingToken.IsCancellationRequested)
                {
                    foreach (var file in metadataDirectory.EnumerateFiles("*.json"))
                    {
                        await PublishManifestAsync(
                            file, publishedDirectory, channel, stoppingToken);
                    }

                    await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogWarning(
                    exception,
                    "Publisher interrupted. Retrying in five seconds");

                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }

    private async Task PublishManifestAsync(
        FileInfo file,
        DirectoryInfo publishedDirectory,
        IChannel channel,
        CancellationToken cancellationToken)
    {
        UploadManifest? manifest;

        try
        {
            var json = await File.ReadAllTextAsync(file.FullName, cancellationToken);
            manifest = JsonSerializer.Deserialize<UploadManifest>(json);
        }
        catch (JsonException exception)
        {
            logger.LogWarning(exception, "Invalid JSON in {FileName}", file.Name);
            return;
        }

        var job = manifest?.ProcessingJob;

        if (job is null || job.Id == Guid.Empty || job.VideoId == Guid.Empty)
        {
            logger.LogWarning("Missing job or video ID in {FileName}", file.Name);
            return;
        }

        var markerPath = Path.Combine(
            publishedDirectory.FullName, $"{job.Id}.sent");

        if (File.Exists(markerPath))
            return;

        var message = new VideoProcessingRequested(job.Id, job.VideoId);

        var properties = new BasicProperties
        {
            MessageId = job.Id.ToString(),
            ContentType = "application/json",
            Persistent = true
        };

        await channel.BasicPublishAsync(
            exchange: "",
            routingKey: QueueName,
            mandatory: true,
            basicProperties: properties,
            body: JsonSerializer.SerializeToUtf8Bytes(message),
            cancellationToken: cancellationToken);

        await File.WriteAllTextAsync(markerPath, "", cancellationToken);

        logger.LogInformation(
            "JobPublished JobId={JobId} VideoId={VideoId} Queue={QueueName}",
            job.Id, job.VideoId, QueueName);
    }
}