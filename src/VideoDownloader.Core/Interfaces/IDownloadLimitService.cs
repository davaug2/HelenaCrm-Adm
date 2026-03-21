namespace VideoDownloader.Core.Interfaces;

using VideoDownloader.Core.Enums;

public class DownloadAuthorizationResult
{
    public bool Allowed { get; set; }
    public int DownloadsUsed { get; set; }
    public int DownloadsLimit { get; set; }
    public int DownloadsRemaining => DownloadsLimit - DownloadsUsed;
    public string? Reason { get; set; }
}

public interface IDownloadLimitService
{
    Task<DownloadAuthorizationResult> CheckDownloadAllowedAsync(Guid userId, string deviceFingerprint);
    Task RecordDownloadAsync(Guid userId, string deviceFingerprint, string url, VideoSource source, string? title, long? fileSizeBytes, bool success, string? errorMessage, string? outputFormat);
    int GetMonthlyLimit(SubscriptionPlan plan);
}
