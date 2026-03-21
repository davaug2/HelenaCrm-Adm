namespace VideoDownloader.Api.DTOs;

using System.ComponentModel.DataAnnotations;

public class CheckDownloadRequestDto
{
    [Required]
    public string DeviceFingerprint { get; set; } = string.Empty;
}

public class CheckDownloadResponseDto
{
    public bool Allowed { get; set; }
    public int DownloadsUsed { get; set; }
    public int DownloadsLimit { get; set; }
    public int DownloadsRemaining { get; set; }
    public string? Reason { get; set; }
}
