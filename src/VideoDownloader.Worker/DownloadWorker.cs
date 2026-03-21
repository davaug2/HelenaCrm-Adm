namespace VideoDownloader.Worker;

using Microsoft.Extensions.Options;
using VideoDownloader.Core.Enums;
using VideoDownloader.Core.Interfaces;
using VideoDownloader.Infrastructure.Configuration;

public class DownloadWorker : BackgroundService
{
    private readonly IDownloadQueueService _queueService;
    private readonly IVideoDownloaderResolver _downloaderResolver;
    private readonly IStorageService _storageService;
    private readonly DownloadSettings _downloadSettings;
    private readonly ILogger<DownloadWorker> _logger;

    public DownloadWorker(
        IDownloadQueueService queueService,
        IVideoDownloaderResolver downloaderResolver,
        IStorageService storageService,
        IOptions<DownloadSettings> downloadSettings,
        ILogger<DownloadWorker> logger)
    {
        _queueService = queueService;
        _downloaderResolver = downloaderResolver;
        _storageService = storageService;
        _downloadSettings = downloadSettings.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Download Worker started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var request = await _queueService.DequeueAsync(stoppingToken);

                if (request == null)
                {
                    await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
                    continue;
                }

                await ProcessDownloadAsync(request, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error in download worker loop");
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }

        _logger.LogInformation("Download Worker stopped");
    }

    private async Task ProcessDownloadAsync(Core.Models.DownloadRequest request, CancellationToken cancellationToken)
    {
        var tempPath = Path.Combine(_downloadSettings.TempDirectory, request.Id.ToString());

        try
        {
            // Update status to Downloading
            request.Status = DownloadStatus.Downloading;
            await _queueService.UpdateStatusAsync(request);

            _logger.LogInformation("Processing download {Id}: {Url}", request.Id, request.Url);

            // Resolve the appropriate downloader for this URL
            var downloader = _downloaderResolver.Resolve(request.Url);

            // Download video
            var downloadResult = await downloader.DownloadAsync(request.Url, tempPath, cancellationToken);

            if (!downloadResult.Success)
            {
                request.Status = DownloadStatus.Failed;
                request.ErrorMessage = downloadResult.ErrorMessage;
                await _queueService.UpdateStatusAsync(request);
                _logger.LogWarning("Download failed for {Id}: {Error}", request.Id, downloadResult.ErrorMessage);
                return;
            }

            request.Title = downloadResult.Title;

            // Upload to S3
            request.Status = DownloadStatus.Uploading;
            await _queueService.UpdateStatusAsync(request);

            var s3Key = $"videos/{request.Source}/{request.Id}/{Path.GetFileName(downloadResult.FilePath)}";
            var uploadResult = await _storageService.UploadFileAsync(downloadResult.FilePath!, s3Key, cancellationToken);

            if (!uploadResult.Success)
            {
                request.Status = DownloadStatus.Failed;
                request.ErrorMessage = uploadResult.ErrorMessage;
                await _queueService.UpdateStatusAsync(request);
                _logger.LogWarning("Upload failed for {Id}: {Error}", request.Id, uploadResult.ErrorMessage);
                return;
            }

            // Success
            request.Status = DownloadStatus.Completed;
            request.S3Key = uploadResult.Key;
            request.S3Url = uploadResult.Url;
            request.FileSizeBytes = uploadResult.FileSizeBytes;
            request.CompletedAt = DateTime.UtcNow;
            await _queueService.UpdateStatusAsync(request);

            _logger.LogInformation("Download completed for {Id}: {S3Key} ({Size} bytes)",
                request.Id, uploadResult.Key, uploadResult.FileSizeBytes);
        }
        catch (Exception ex)
        {
            request.Status = DownloadStatus.Failed;
            request.ErrorMessage = ex.Message;
            await _queueService.UpdateStatusAsync(request);
            _logger.LogError(ex, "Error processing download {Id}", request.Id);
        }
        finally
        {
            // Clean up temp files
            try
            {
                if (Directory.Exists(tempPath))
                    Directory.Delete(tempPath, recursive: true);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to clean up temp directory {Path}", tempPath);
            }
        }
    }
}
