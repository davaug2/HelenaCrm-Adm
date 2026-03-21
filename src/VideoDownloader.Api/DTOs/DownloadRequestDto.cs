namespace VideoDownloader.Api.DTOs;

using System.ComponentModel.DataAnnotations;

public class DownloadRequestDto
{
    [Required]
    [Url]
    public string Url { get; set; } = string.Empty;
}
