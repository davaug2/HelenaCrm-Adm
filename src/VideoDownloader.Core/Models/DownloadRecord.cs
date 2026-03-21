namespace VideoDownloader.Core.Models;

using VideoDownloader.Core.Enums;

public class DownloadRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Url { get; set; } = string.Empty;
    public VideoSource Source { get; set; }
    public string? Title { get; set; }
    public long? FileSizeBytes { get; set; }
    public string? OutputFormat { get; set; }
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public string DeviceFingerprint { get; set; } = string.Empty;
    public DateTime DownloadedAt { get; set; } = DateTime.UtcNow;

    public Guid UserId { get; set; }
    public AppUser User { get; set; } = null!;
}
