namespace VideoDownloader.Infrastructure.Services;

using Microsoft.EntityFrameworkCore;
using VideoDownloader.Core.Interfaces;
using VideoDownloader.Core.Models;
using VideoDownloader.Infrastructure.Data;

public class DeviceService : IDeviceService
{
    private readonly AppDbContext _db;

    public DeviceService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<UserDevice> RegisterDeviceAsync(Guid userId, string deviceFingerprint, string? os, string? appVersion, string? machineName)
    {
        var device = await _db.Devices
            .FirstOrDefaultAsync(d => d.UserId == userId && d.DeviceFingerprint == deviceFingerprint);

        if (device != null)
        {
            device.LastSeenAt = DateTime.UtcNow;
            if (os != null) device.OperatingSystem = os;
            if (appVersion != null) device.AppVersion = appVersion;
            if (machineName != null) device.MachineName = machineName;
            await _db.SaveChangesAsync();
            return device;
        }

        device = new UserDevice
        {
            UserId = userId,
            DeviceFingerprint = deviceFingerprint,
            OperatingSystem = os,
            AppVersion = appVersion,
            MachineName = machineName
        };

        _db.Devices.Add(device);
        await _db.SaveChangesAsync();
        return device;
    }

    public async Task<IReadOnlyList<Guid>> GetUserIdsByDeviceFingerprintAsync(string deviceFingerprint)
    {
        return await _db.Devices
            .Where(d => d.DeviceFingerprint == deviceFingerprint)
            .Select(d => d.UserId)
            .Distinct()
            .ToListAsync();
    }

    public async Task<int> GetMonthlyDownloadCountByDeviceAsync(string deviceFingerprint)
    {
        var startOfMonth = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        return await _db.DownloadRecords
            .Where(d => d.DeviceFingerprint == deviceFingerprint
                        && d.Success
                        && d.DownloadedAt >= startOfMonth)
            .CountAsync();
    }
}
