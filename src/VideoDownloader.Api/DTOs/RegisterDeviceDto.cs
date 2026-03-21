namespace VideoDownloader.Api.DTOs;

using System.ComponentModel.DataAnnotations;

public class RegisterDeviceDto
{
    [Required]
    public string DeviceFingerprint { get; set; } = string.Empty;

    public string? OperatingSystem { get; set; }
    public string? AppVersion { get; set; }
    public string? MachineName { get; set; }
}
