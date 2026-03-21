namespace VideoDownloader.Api.DTOs;

using System.ComponentModel.DataAnnotations;

public class TelemetryEventDto
{
    [Required]
    public string EventType { get; set; } = string.Empty;

    public string? EventData { get; set; }

    [Required]
    public string DeviceFingerprint { get; set; } = string.Empty;

    public string? AppVersion { get; set; }
    public string? OperatingSystem { get; set; }
    public DateTime? OccurredAt { get; set; }
}

public class TelemetryBatchDto
{
    [Required]
    public List<TelemetryEventDto> Events { get; set; } = new();
}
