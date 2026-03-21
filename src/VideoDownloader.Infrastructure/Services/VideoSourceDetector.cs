namespace VideoDownloader.Infrastructure.Services;

using VideoDownloader.Core.Enums;

public static class VideoSourceDetector
{
    public static VideoSource Detect(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
            return VideoSource.Other;

        var host = uri.Host.ToLowerInvariant();

        return host switch
        {
            _ when host.Contains("youtube.com") || host.Contains("youtu.be") => VideoSource.YouTube,
            _ when host.Contains("vimeo.com") => VideoSource.Vimeo,
            _ when host.Contains("twitter.com") || host.Contains("x.com") => VideoSource.Twitter,
            _ when host.Contains("instagram.com") => VideoSource.Instagram,
            _ when host.Contains("tiktok.com") => VideoSource.TikTok,
            _ => VideoSource.Other
        };
    }
}
