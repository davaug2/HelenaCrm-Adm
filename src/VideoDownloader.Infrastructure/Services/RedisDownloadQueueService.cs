namespace VideoDownloader.Infrastructure.Services;

using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StackExchange.Redis;
using VideoDownloader.Core.Interfaces;
using VideoDownloader.Core.Models;
using VideoDownloader.Infrastructure.Configuration;

public class RedisDownloadQueueService : IDownloadQueueService
{
    private readonly IConnectionMultiplexer _redis;
    private readonly RedisSettings _settings;
    private readonly ILogger<RedisDownloadQueueService> _logger;

    public RedisDownloadQueueService(
        IConnectionMultiplexer redis,
        IOptions<RedisSettings> settings,
        ILogger<RedisDownloadQueueService> logger)
    {
        _redis = redis;
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task EnqueueAsync(DownloadRequest request)
    {
        var db = _redis.GetDatabase();
        var json = JsonSerializer.Serialize(request);

        await db.ListRightPushAsync(_settings.QueueName, json);
        await db.HashSetAsync(_settings.StatusHashName, request.Id.ToString(), json);

        _logger.LogInformation("Enqueued download request {Id} for {Url}", request.Id, request.Url);
    }

    public async Task<DownloadRequest?> DequeueAsync(CancellationToken cancellationToken = default)
    {
        var db = _redis.GetDatabase();
        var value = await db.ListLeftPopAsync(_settings.QueueName);

        if (value.IsNullOrEmpty)
            return null;

        return JsonSerializer.Deserialize<DownloadRequest>(value!);
    }

    public async Task UpdateStatusAsync(DownloadRequest request)
    {
        var db = _redis.GetDatabase();
        var json = JsonSerializer.Serialize(request);
        await db.HashSetAsync(_settings.StatusHashName, request.Id.ToString(), json);
    }

    public async Task<DownloadRequest?> GetByIdAsync(Guid id)
    {
        var db = _redis.GetDatabase();
        var value = await db.HashGetAsync(_settings.StatusHashName, id.ToString());

        if (value.IsNullOrEmpty)
            return null;

        return JsonSerializer.Deserialize<DownloadRequest>(value!);
    }

    public async Task<IEnumerable<DownloadRequest>> GetAllAsync()
    {
        var db = _redis.GetDatabase();
        var entries = await db.HashGetAllAsync(_settings.StatusHashName);

        return entries
            .Select(e => JsonSerializer.Deserialize<DownloadRequest>(e.Value!))
            .Where(r => r != null)
            .Cast<DownloadRequest>()
            .OrderByDescending(r => r.CreatedAt);
    }
}
