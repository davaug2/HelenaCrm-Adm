namespace VideoDownloader.Infrastructure.Services;

using Amazon.S3;
using Amazon.S3.Model;
using Amazon.S3.Transfer;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VideoDownloader.Core.Interfaces;
using VideoDownloader.Infrastructure.Configuration;

public class S3StorageService : IStorageService
{
    private readonly IAmazonS3 _s3Client;
    private readonly S3Settings _settings;
    private readonly ILogger<S3StorageService> _logger;

    public S3StorageService(IAmazonS3 s3Client, IOptions<S3Settings> settings, ILogger<S3StorageService> logger)
    {
        _s3Client = s3Client;
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task<StorageUploadResult> UploadFileAsync(string filePath, string key, CancellationToken cancellationToken = default)
    {
        try
        {
            await EnsureBucketExistsAsync(cancellationToken);

            var fileInfo = new FileInfo(filePath);

            using var transferUtility = new TransferUtility(_s3Client);
            var uploadRequest = new TransferUtilityUploadRequest
            {
                BucketName = _settings.BucketName,
                Key = key,
                FilePath = filePath,
                ContentType = GetContentType(filePath)
            };

            _logger.LogInformation("Uploading {FilePath} to S3 key {Key}", filePath, key);

            await transferUtility.UploadAsync(uploadRequest, cancellationToken);

            var url = $"https://{_settings.BucketName}.s3.{_settings.Region}.amazonaws.com/{key}";

            return new StorageUploadResult
            {
                Success = true,
                Key = key,
                Url = url,
                FileSizeBytes = fileInfo.Length
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to upload {FilePath} to S3", filePath);
            return new StorageUploadResult
            {
                Success = false,
                ErrorMessage = ex.Message
            };
        }
    }

    public async Task<string> GetPresignedUrlAsync(string key, TimeSpan expiration)
    {
        var request = new GetPreSignedUrlRequest
        {
            BucketName = _settings.BucketName,
            Key = key,
            Expires = DateTime.UtcNow.Add(expiration)
        };

        return await _s3Client.GetPreSignedURLAsync(request);
    }

    private async Task EnsureBucketExistsAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _s3Client.EnsureBucketExistsAsync(_settings.BucketName);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not verify bucket existence, proceeding anyway");
        }
    }

    private static string GetContentType(string filePath)
    {
        return Path.GetExtension(filePath).ToLowerInvariant() switch
        {
            ".mp4" => "video/mp4",
            ".webm" => "video/webm",
            ".mkv" => "video/x-matroska",
            ".avi" => "video/x-msvideo",
            ".mov" => "video/quicktime",
            ".flv" => "video/x-flv",
            _ => "application/octet-stream"
        };
    }
}
