namespace VideoDownloader.Core.Models;

using VideoDownloader.Core.Enums;

public class AppUser
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Auth0Id { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? DisplayName { get; set; }
    public string? AvatarUrl { get; set; }
    public SubscriptionPlan Plan { get; set; } = SubscriptionPlan.Free;
    public string? StripeCustomerId { get; set; }
    public string? StripeSubscriptionId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastLoginAt { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<UserDevice> Devices { get; set; } = new List<UserDevice>();
    public ICollection<DownloadRecord> DownloadRecords { get; set; } = new List<DownloadRecord>();
}
