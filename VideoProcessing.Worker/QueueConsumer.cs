using System.Text;
using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using VideoProcessing.Worker.Services;

namespace VideoProcessing.Worker;

public sealed class QueueConsumer(
    IConfiguration configuration,
    ILogger<QueueConsumer> logger,
    VideoProcessor videoProcessor) : BackgroundService
{
    private const string QueueName = "video.processing";

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = configuration["RabbitHost"] ?? "rabbitmq",
            UserName = configuration["RabbitUser"] ?? "video",
            Password = configuration["RabbitPassword"]
                ?? throw new InvalidOperationException(
                    "RabbitPassword configuration is missing.")
        };

        logger.LogInformation("Connecting to RabbitMQ...");

        await using var connection =
            await factory.CreateConnectionAsync(stoppingToken);

        await using var channel =
            await connection.CreateChannelAsync(
                cancellationToken: stoppingToken);

        await channel.QueueDeclareAsync(
            queue: QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: stoppingToken);

        await channel.BasicQosAsync(
            prefetchSize: 0,
            prefetchCount: 1,
            global: false,
            cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);

        consumer.ReceivedAsync += async (_, eventArgs) =>
        {
            try
            {
                var message = Encoding.UTF8.GetString(eventArgs.Body.ToArray());

                var job = JsonSerializer.Deserialize<VideoProcessingRequested>(
                    message);

                if (job is null)
                    throw new InvalidOperationException(
                        "Received an invalid processing message.");

                logger.LogInformation(
                    "Received video processing job {JobId} for video {VideoId}",
                    job.JobId,
                    job.VideoId);

                await videoProcessor.ProcessAsync(
                    job.JobId,
                    job.VideoId,
                    stoppingToken);

                await channel.BasicAckAsync(
                    eventArgs.DeliveryTag,
                    multiple: false,
                    cancellationToken: stoppingToken);

                logger.LogInformation(
                    "Successfully processed job {JobId}",
                    job.JobId);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Video processing failed. Requeuing message.");

                try
                {
                    await channel.BasicNackAsync(
                        eventArgs.DeliveryTag,
                        multiple: false,
                        requeue: true,
                        cancellationToken: stoppingToken);
                }
                catch (Exception nackException)
                {
                    logger.LogError(
                        nackException,
                        "Could not reject the message. RabbitMQ should redeliver it if the channel closes.");
                }
            }
        };

        await channel.BasicConsumeAsync(
            queue: QueueName,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);

        logger.LogInformation(
            "Video processing consumer is listening on queue {QueueName}",
            QueueName);

        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException)
            when (stoppingToken.IsCancellationRequested)
        {
            logger.LogInformation("Video processing consumer is stopping.");
        }
    }

    private sealed record VideoProcessingRequested(
        Guid JobId,
        Guid VideoId);
}