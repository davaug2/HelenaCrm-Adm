namespace VideoDownloader.Infrastructure.Configuration;

public class DownloadSettings
{
    public const string SectionName = "Download";

    public string TempDirectory { get; set; } = "/tmp/video-downloads";
    public string YtDlpPath { get; set; } = "yt-dlp";
    public string OutputFormat { get; set; } = "mp4";
    public string Quality { get; set; } = "best";
    public string? CookiesFile { get; set; }
    public string? InstagramSessionId { get; set; }
}
