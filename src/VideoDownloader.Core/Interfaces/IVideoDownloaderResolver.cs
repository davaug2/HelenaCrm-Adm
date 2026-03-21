namespace VideoDownloader.Core.Interfaces;

public interface IVideoDownloaderResolver
{
    IVideoDownloader Resolve(string url);
}
