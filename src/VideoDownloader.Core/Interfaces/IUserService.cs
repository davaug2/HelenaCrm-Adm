namespace VideoDownloader.Core.Interfaces;

using VideoDownloader.Core.Models;

public interface IUserService
{
    Task<AppUser> GetOrCreateUserAsync(string auth0Id, string email, string? displayName, string? avatarUrl);
    Task<AppUser?> GetByAuth0IdAsync(string auth0Id);
    Task<AppUser?> GetByIdAsync(Guid id);
    Task UpdateLastLoginAsync(Guid userId);
    Task UpdateStripeInfoAsync(Guid userId, string stripeCustomerId, string? stripeSubscriptionId);
    Task UpdatePlanAsync(Guid userId, Enums.SubscriptionPlan plan);
}
