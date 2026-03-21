namespace VideoDownloader.Core.Models;

using VideoDownloader.Core.Enums;

public class TelemetryEvent
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public TelemetryEventType EventType { get; set; }
    public string? EventData { get; set; }
    public string? AppVersion { get; set; }
    public string? OperatingSystem { get; set; }
    public string DeviceFingerprint { get; set; } = string.Empty;
    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;
    public DateTime ReceivedAt { get; set; } = DateTime.UtcNow;

    public Guid? UserId { get; set; }
    public AppUser? User { get; set; }
}
