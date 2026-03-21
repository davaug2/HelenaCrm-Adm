namespace VideoDownloader.Api.DTOs;

public class UserProfileDto
{
    public Guid Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string? DisplayName { get; set; }
    public string? AvatarUrl { get; set; }
    public string Plan { get; set; } = "Free";
    public int DownloadsUsed { get; set; }
    public int DownloadsLimit { get; set; }
    public int DownloadsRemaining { get; set; }
    public DateTime CreatedAt { get; set; }
}
