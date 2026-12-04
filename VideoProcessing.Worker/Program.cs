using VideoProcessing.Worker;
using VideoProcessing.Worker.Services;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddHostedService<QueueConsumer>();

builder.Services.AddSingleton<MetadataExtractor>();
builder.Services.AddSingleton<ThumbnailGenerator>();
builder.Services.AddSingleton<VideoProcessor>();

var host = builder.Build();
host.Run();
