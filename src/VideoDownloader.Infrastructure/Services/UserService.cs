namespace VideoDownloader.Infrastructure.Services;

using Microsoft.EntityFrameworkCore;
using VideoDownloader.Core.Enums;
using VideoDownloader.Core.Interfaces;
using VideoDownloader.Core.Models;
using VideoDownloader.Infrastructure.Data;

public class UserService : IUserService
{
    private readonly AppDbContext _db;

    public UserService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<AppUser> GetOrCreateUserAsync(string auth0Id, string email, string? displayName, string? avatarUrl)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Auth0Id == auth0Id);
        if (user != null)
        {
            user.LastLoginAt = DateTime.UtcNow;
            if (displayName != null) user.DisplayName = displayName;
            if (avatarUrl != null) user.AvatarUrl = avatarUrl;
            await _db.SaveChangesAsync();
            return user;
        }

        user = new AppUser
        {
            Auth0Id = auth0Id,
            Email = email,
            DisplayName = displayName,
            AvatarUrl = avatarUrl,
            LastLoginAt = DateTime.UtcNow
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        return user;
    }

    public async Task<AppUser?> GetByAuth0IdAsync(string auth0Id)
    {
        return await _db.Users.FirstOrDefaultAsync(u => u.Auth0Id == auth0Id);
    }

    public async Task<AppUser?> GetByIdAsync(Guid id)
    {
        return await _db.Users.FindAsync(id);
    }

    public async Task UpdateLastLoginAsync(Guid userId)
    {
        var user = await _db.Users.FindAsync(userId);
        if (user != null)
        {
            user.LastLoginAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
        }
    }

    public async Task UpdateStripeInfoAsync(Guid userId, string stripeCustomerId, string? stripeSubscriptionId)
    {
        var user = await _db.Users.FindAsync(userId);
        if (user != null)
        {
            user.StripeCustomerId = stripeCustomerId;
            user.StripeSubscriptionId = stripeSubscriptionId;
            await _db.SaveChangesAsync();
        }
    }

    public async Task UpdatePlanAsync(Guid userId, SubscriptionPlan plan)
    {
        var user = await _db.Users.FindAsync(userId);
        if (user != null)
        {
            user.Plan = plan;
            await _db.SaveChangesAsync();
        }
    }
}
