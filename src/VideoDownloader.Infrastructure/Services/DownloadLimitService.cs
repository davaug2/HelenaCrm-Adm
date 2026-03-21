namespace VideoDownloader.Infrastructure.Services;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VideoDownloader.Core.Enums;
using VideoDownloader.Core.Interfaces;
using VideoDownloader.Core.Models;
using VideoDownloader.Infrastructure.Configuration;
using VideoDownloader.Infrastructure.Data;

public class DownloadLimitService : IDownloadLimitService
{
    private readonly AppDbContext _db;
    private readonly PlanLimitsSettings _limits;

    public DownloadLimitService(AppDbContext db, IOptions<PlanLimitsSettings> limits)
    {
        _db = db;
        _limits = limits.Value;
    }

    public async Task<DownloadAuthorizationResult> CheckDownloadAllowedAsync(Guid userId, string deviceFingerprint)
    {
        var user = await _db.Users.FindAsync(userId);
        if (user == null || !user.IsActive)
        {
            return new DownloadAuthorizationResult
            {
                Allowed = false,
                Reason = "User not found or inactive"
            };
        }

        var monthlyLimit = GetMonthlyLimit(user.Plan);

        // For paid plans, count downloads per user account
        if (user.Plan != SubscriptionPlan.Free)
        {
            var userDownloads = await GetMonthlyDownloadCountByUserAsync(userId);
            return new DownloadAuthorizationResult
            {
                Allowed = userDownloads < monthlyLimit,
                DownloadsUsed = userDownloads,
                DownloadsLimit = monthlyLimit,
                Reason = userDownloads >= monthlyLimit ? "Monthly download limit reached for your plan" : null
            };
        }

        // For free plans, count downloads per DEVICE across ALL accounts on that device
        // This prevents abuse via multiple free accounts on the same machine
        var deviceDownloads = await GetMonthlyDownloadCountByDeviceAsync(deviceFingerprint);

        // Also check: what's the best plan among all users on this device?
        var bestPlanOnDevice = await GetBestPlanOnDeviceAsync(deviceFingerprint);
        var effectiveLimit = GetMonthlyLimit(bestPlanOnDevice);

        return new DownloadAuthorizationResult
        {
            Allowed = deviceDownloads < effectiveLimit,
            DownloadsUsed = deviceDownloads,
            DownloadsLimit = effectiveLimit,
            Reason = deviceDownloads >= effectiveLimit
                ? "Monthly download limit reached for this device. Upgrade your plan for more downloads."
                : null
        };
    }

    public async Task RecordDownloadAsync(Guid userId, string deviceFingerprint, string url,
        VideoSource source, string? title, long? fileSizeBytes, bool success, string? errorMessage, string? outputFormat)
    {
        var record = new DownloadRecord
        {
            UserId = userId,
            DeviceFingerprint = deviceFingerprint,
            Url = url,
            Source = source,
            Title = title,
            FileSizeBytes = fileSizeBytes,
            Success = success,
            ErrorMessage = errorMessage,
            OutputFormat = outputFormat
        };

        _db.DownloadRecords.Add(record);
        await _db.SaveChangesAsync();
    }

    public int GetMonthlyLimit(SubscriptionPlan plan)
    {
        return plan switch
        {
            SubscriptionPlan.Free => _limits.FreeMonthlyDownloads,
            SubscriptionPlan.Basic => _limits.BasicMonthlyDownloads,
            SubscriptionPlan.Pro => _limits.ProMonthlyDownloads,
            SubscriptionPlan.Enterprise => _limits.EnterpriseMonthlyDownloads,
            _ => _limits.FreeMonthlyDownloads
        };
    }

    private async Task<int> GetMonthlyDownloadCountByUserAsync(Guid userId)
    {
        var startOfMonth = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        return await _db.DownloadRecords
            .Where(d => d.UserId == userId && d.Success && d.DownloadedAt >= startOfMonth)
            .CountAsync();
    }

    private async Task<int> GetMonthlyDownloadCountByDeviceAsync(string deviceFingerprint)
    {
        var startOfMonth = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        return await _db.DownloadRecords
            .Where(d => d.DeviceFingerprint == deviceFingerprint && d.Success && d.DownloadedAt >= startOfMonth)
            .CountAsync();
    }

    private async Task<SubscriptionPlan> GetBestPlanOnDeviceAsync(string deviceFingerprint)
    {
        var userIds = await _db.Devices
            .Where(d => d.DeviceFingerprint == deviceFingerprint)
            .Select(d => d.UserId)
            .Distinct()
            .ToListAsync();

        if (!userIds.Any())
            return SubscriptionPlan.Free;

        var plans = await _db.Users
            .Where(u => userIds.Contains(u.Id))
            .Select(u => u.Plan)
            .ToListAsync();

        return plans.Max();
    }
}
