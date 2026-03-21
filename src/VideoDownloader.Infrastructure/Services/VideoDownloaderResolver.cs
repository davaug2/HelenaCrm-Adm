namespace VideoDownloader.Infrastructure.Services;

using Microsoft.Extensions.Logging;
using VideoDownloader.Core.Interfaces;

public class VideoDownloaderResolver : IVideoDownloaderResolver
{
    private readonly IEnumerable<IVideoDownloader> _downloaders;
    private readonly ILogger<VideoDownloaderResolver> _logger;

    public VideoDownloaderResolver(IEnumerable<IVideoDownloader> downloaders, ILogger<VideoDownloaderResolver> logger)
    {
        _downloaders = downloaders;
        _logger = logger;
    }

    public IVideoDownloader Resolve(string url)
    {
        var downloader = _downloaders.FirstOrDefault(d => d.CanHandle(url));

        if (downloader == null)
            throw new NotSupportedException($"No downloader found for URL: {url}");

        _logger.LogInformation("Resolved downloader {Downloader} for {Url}", downloader.GetType().Name, url);
        return downloader;
    }
}
