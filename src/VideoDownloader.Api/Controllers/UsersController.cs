namespace VideoDownloader.Api.Controllers;

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VideoDownloader.Api.DTOs;
using VideoDownloader.Core.Interfaces;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class UsersController : ControllerBase
{
    private readonly IUserService _userService;
    private readonly IDownloadLimitService _downloadLimitService;
    private readonly IDeviceService _deviceService;

    public UsersController(IUserService userService, IDownloadLimitService downloadLimitService, IDeviceService deviceService)
    {
        _userService = userService;
        _downloadLimitService = downloadLimitService;
        _deviceService = deviceService;
    }

    [HttpGet("me")]
    public async Task<ActionResult<UserProfileDto>> GetProfile([FromQuery] string? deviceFingerprint)
    {
        var auth0Id = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub");

        if (string.IsNullOrEmpty(auth0Id))
            return Unauthorized();

        var email = User.FindFirstValue(ClaimTypes.Email) ?? User.FindFirstValue("email") ?? "";
        var name = User.FindFirstValue(ClaimTypes.Name) ?? User.FindFirstValue("name");
        var picture = User.FindFirstValue("picture");

        var user = await _userService.GetOrCreateUserAsync(auth0Id, email, name, picture);

        var limit = _downloadLimitService.GetMonthlyLimit(user.Plan);
        var used = 0;

        if (!string.IsNullOrEmpty(deviceFingerprint))
        {
            var result = await _downloadLimitService.CheckDownloadAllowedAsync(user.Id, deviceFingerprint);
            used = result.DownloadsUsed;
            limit = result.DownloadsLimit;
        }

        return Ok(new UserProfileDto
        {
            Id = user.Id,
            Email = user.Email,
            DisplayName = user.DisplayName,
            AvatarUrl = user.AvatarUrl,
            Plan = user.Plan.ToString(),
            DownloadsUsed = used,
            DownloadsLimit = limit,
            DownloadsRemaining = limit - used,
            CreatedAt = user.CreatedAt
        });
    }

    [HttpPost("devices")]
    public async Task<IActionResult> RegisterDevice([FromBody] RegisterDeviceDto dto)
    {
        var user = await GetCurrentUserAsync();
        if (user == null) return Unauthorized();

        await _deviceService.RegisterDeviceAsync(
            user.Id, dto.DeviceFingerprint, dto.OperatingSystem, dto.AppVersion, dto.MachineName);

        return Ok();
    }

    private async Task<Core.Models.AppUser?> GetCurrentUserAsync()
    {
        var auth0Id = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub");

        if (string.IsNullOrEmpty(auth0Id)) return null;
        return await _userService.GetByAuth0IdAsync(auth0Id);
    }
}
