namespace VideoDownloader.Core.Interfaces;

public interface IVideoDownloader
{
    bool CanHandle(string url);
    Task<VideoDownloadResult> DownloadAsync(string url, string outputPath, CancellationToken cancellationToken = default);
}

public class VideoDownloadResult
{
    public bool Success { get; set; }
    public string? FilePath { get; set; }
    public string? Title { get; set; }
    public string? ErrorMessage { get; set; }
}
