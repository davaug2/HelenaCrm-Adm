using Amazon.S3;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using StackExchange.Redis;
using VideoDownloader.Core.Interfaces;
using VideoDownloader.Infrastructure.Configuration;
using VideoDownloader.Infrastructure.Data;
using VideoDownloader.Infrastructure.Services;

var builder = WebApplication.CreateBuilder(args);

// Configuration
builder.Services.Configure<S3Settings>(builder.Configuration.GetSection(S3Settings.SectionName));
builder.Services.Configure<RedisSettings>(builder.Configuration.GetSection(RedisSettings.SectionName));
builder.Services.Configure<DownloadSettings>(builder.Configuration.GetSection(DownloadSettings.SectionName));
builder.Services.Configure<Auth0Settings>(builder.Configuration.GetSection(Auth0Settings.SectionName));
builder.Services.Configure<StripeSettings>(builder.Configuration.GetSection(StripeSettings.SectionName));
builder.Services.Configure<PlanLimitsSettings>(builder.Configuration.GetSection(PlanLimitsSettings.SectionName));

// PostgreSQL + EF Core
var dbConnectionString = builder.Configuration.GetSection("Database:ConnectionString").Value
    ?? "Host=localhost;Database=videodownloader;Username=postgres;Password=postgres";
builder.Services.AddDbContext<AppDbContext>(options => options.UseNpgsql(dbConnectionString));

// Auth0 JWT Authentication
var auth0Domain = builder.Configuration["Auth0:Domain"] ?? "";
var auth0Audience = builder.Configuration["Auth0:Audience"] ?? "";

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Authority = $"https://{auth0Domain}/";
        options.Audience = auth0Audience;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true
        };
    });

builder.Services.AddAuthorization();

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
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IDeviceService, DeviceService>();
builder.Services.AddScoped<IDownloadLimitService, DownloadLimitService>();
builder.Services.AddScoped<ITelemetryService, TelemetryService>();
builder.Services.AddScoped<IStripeService, StripeService>();

// Video downloaders (order matters: specific first, generic fallback last)
builder.Services.AddSingleton<IVideoDownloader, TikTokDownloader>();
builder.Services.AddSingleton<IVideoDownloader, InstagramDownloader>();
builder.Services.AddSingleton<IVideoDownloader, YtDlpDownloader>();
builder.Services.AddSingleton<IVideoDownloaderResolver, VideoDownloaderResolver>();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Auto-migrate database
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}

app.UseSwagger();
app.UseSwaggerUI();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
