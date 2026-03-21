namespace VideoDownloader.Core.Models;

using VideoDownloader.Core.Enums;

public class DownloadRequest
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Url { get; set; } = string.Empty;
    public VideoSource Source { get; set; }
    public DownloadStatus Status { get; set; } = DownloadStatus.Queued;
    public string? Title { get; set; }
    public string? S3Key { get; set; }
    public string? S3Url { get; set; }
    public string? ErrorMessage { get; set; }
    public long? FileSizeBytes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }
}
