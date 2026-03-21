using Amazon.S3;
using StackExchange.Redis;
using VideoDownloader.Core.Interfaces;
using VideoDownloader.Infrastructure.Configuration;
using VideoDownloader.Infrastructure.Services;

var builder = WebApplication.CreateBuilder(args);

// Configuration
builder.Services.Configure<S3Settings>(builder.Configuration.GetSection(S3Settings.SectionName));
builder.Services.Configure<RedisSettings>(builder.Configuration.GetSection(RedisSettings.SectionName));
builder.Services.Configure<DownloadSettings>(builder.Configuration.GetSection(DownloadSettings.SectionName));

// Redis
var redisConnectionString = builder.Configuration.GetSection("Redis:ConnectionString").Value ?? "localhost:6379";
builder.Services.AddSingleton<IConnectionMultiplexer>(ConnectionMultiplexer.Connect(redisConnectionString));

// AWS S3
var s3Settings = builder.Configuration.GetSection(S3Settings.SectionName).Get<S3Settings>() ?? new S3Settings();
builder.Services.AddSingleton<IAmazonS3>(_ =>
{
    var config = new AmazonS3Config
    {
        RegionEndpoint = Amazon.RegionEndpoint.GetBySystemName(s3Settings.Region),
        ForcePathStyle = s3Settings.ForcePathStyle
    };

    if (!string.IsNullOrEmpty(s3Settings.ServiceUrl))
        config.ServiceURL = s3Settings.ServiceUrl;

    if (!string.IsNullOrEmpty(s3Settings.AccessKey) && !string.IsNullOrEmpty(s3Settings.SecretKey))
        return new AmazonS3Client(s3Settings.AccessKey, s3Settings.SecretKey, config);

    return new AmazonS3Client(config);
});

// Services
builder.Services.AddSingleton<IDownloadQueueService, RedisDownloadQueueService>();
builder.Services.AddSingleton<IStorageService, S3StorageService>();

// Video downloaders (order matters: specific first, generic fallback last)
builder.Services.AddSingleton<IVideoDownloader, TikTokDownloader>();
builder.Services.AddSingleton<IVideoDownloader, InstagramDownloader>();
builder.Services.AddSingleton<IVideoDownloader, YtDlpDownloader>();
builder.Services.AddSingleton<IVideoDownloaderResolver, VideoDownloaderResolver>();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();
app.MapControllers();

app.Run();
