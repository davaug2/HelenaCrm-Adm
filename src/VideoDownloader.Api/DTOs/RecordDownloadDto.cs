namespace VideoDownloader.Api.DTOs;

using System.ComponentModel.DataAnnotations;

public class RecordDownloadDto
{
    [Required]
    public string DeviceFingerprint { get; set; } = string.Empty;

    [Required]
    public string Url { get; set; } = string.Empty;

    public string? Title { get; set; }
    public long? FileSizeBytes { get; set; }
    public string? OutputFormat { get; set; }
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
}
