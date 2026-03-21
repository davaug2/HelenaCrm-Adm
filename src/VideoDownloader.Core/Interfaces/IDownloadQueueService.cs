namespace VideoDownloader.Core.Interfaces;

using VideoDownloader.Core.Models;

public interface IDownloadQueueService
{
    Task EnqueueAsync(DownloadRequest request);
    Task<DownloadRequest?> DequeueAsync(CancellationToken cancellationToken = default);
    Task UpdateStatusAsync(DownloadRequest request);
    Task<DownloadRequest?> GetByIdAsync(Guid id);
    Task<IEnumerable<DownloadRequest>> GetAllAsync();
}
