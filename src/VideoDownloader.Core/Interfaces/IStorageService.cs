namespace VideoDownloader.Core.Interfaces;

public interface IStorageService
{
    Task<StorageUploadResult> UploadFileAsync(string filePath, string key, CancellationToken cancellationToken = default);
    Task<string> GetPresignedUrlAsync(string key, TimeSpan expiration);
}

public class StorageUploadResult
{
    public bool Success { get; set; }
    public string? Key { get; set; }
    public string? Url { get; set; }
    public long FileSizeBytes { get; set; }
    public string? ErrorMessage { get; set; }
}
