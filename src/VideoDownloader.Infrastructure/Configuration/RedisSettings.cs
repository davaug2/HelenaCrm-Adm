namespace VideoDownloader.Infrastructure.Configuration;

public class RedisSettings
{
    public const string SectionName = "Redis";

    public string ConnectionString { get; set; } = "localhost:6379";
    public string QueueName { get; set; } = "video-download-queue";
    public string StatusHashName { get; set; } = "video-download-status";
}
