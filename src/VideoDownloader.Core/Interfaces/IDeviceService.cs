namespace VideoDownloader.Core.Interfaces;

using VideoDownloader.Core.Models;

public interface IDeviceService
{
    Task<UserDevice> RegisterDeviceAsync(Guid userId, string deviceFingerprint, string? os, string? appVersion, string? machineName);
    Task<IReadOnlyList<Guid>> GetUserIdsByDeviceFingerprintAsync(string deviceFingerprint);
    Task<int> GetMonthlyDownloadCountByDeviceAsync(string deviceFingerprint);
}
