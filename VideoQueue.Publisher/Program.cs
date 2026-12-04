using VideoQueue.Publisher;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddHostedService<QueuePublisher>();

await builder.Build().RunAsync();