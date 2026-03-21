namespace VideoDownloader.Core.Models;

public class UserDevice
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string DeviceFingerprint { get; set; } = string.Empty;
    public string? OperatingSystem { get; set; }
    public string? AppVersion { get; set; }
    public string? MachineName { get; set; }
    public DateTime FirstSeenAt { get; set; } = DateTime.UtcNow;
    public DateTime LastSeenAt { get; set; } = DateTime.UtcNow;

    public Guid UserId { get; set; }
    public AppUser User { get; set; } = null!;
}
