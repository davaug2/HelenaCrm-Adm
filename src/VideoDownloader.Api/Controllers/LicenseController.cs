namespace VideoDownloader.Api.Controllers;

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VideoDownloader.Api.DTOs;
using VideoDownloader.Core.Interfaces;
using VideoDownloader.Infrastructure.Services;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class LicenseController : ControllerBase
{
    private readonly IUserService _userService;
    private readonly IDownloadLimitService _downloadLimitService;

    public LicenseController(IUserService userService, IDownloadLimitService downloadLimitService)
    {
        _userService = userService;
        _downloadLimitService = downloadLimitService;
    }

    [HttpPost("check-download")]
    public async Task<ActionResult<CheckDownloadResponseDto>> CheckDownload([FromBody] CheckDownloadRequestDto dto)
    {
        var user = await GetCurrentUserAsync();
        if (user == null) return Unauthorized();

        var result = await _downloadLimitService.CheckDownloadAllowedAsync(user.Id, dto.DeviceFingerprint);

        return Ok(new CheckDownloadResponseDto
        {
            Allowed = result.Allowed,
            DownloadsUsed = result.DownloadsUsed,
            DownloadsLimit = result.DownloadsLimit,
            DownloadsRemaining = result.DownloadsRemaining,
            Reason = result.Reason
        });
    }

    [HttpPost("record-download")]
    public async Task<IActionResult> RecordDownload([FromBody] RecordDownloadDto dto)
    {
        var user = await GetCurrentUserAsync();
        if (user == null) return Unauthorized();

        var source = VideoSourceDetector.Detect(dto.Url);

        await _downloadLimitService.RecordDownloadAsync(
            user.Id, dto.DeviceFingerprint, dto.Url, source,
            dto.Title, dto.FileSizeBytes, dto.Success, dto.ErrorMessage, dto.OutputFormat);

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
