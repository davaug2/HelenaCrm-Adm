namespace VideoDownloader.Api.Controllers;

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VideoDownloader.Api.DTOs;
using VideoDownloader.Core.Enums;
using VideoDownloader.Core.Interfaces;
using VideoDownloader.Core.Models;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class TelemetryController : ControllerBase
{
    private readonly ITelemetryService _telemetryService;
    private readonly IUserService _userService;

    public TelemetryController(ITelemetryService telemetryService, IUserService userService)
    {
        _telemetryService = telemetryService;
        _userService = userService;
    }

    [HttpPost]
    public async Task<IActionResult> IngestEvent([FromBody] TelemetryEventDto dto)
    {
        var userId = await GetCurrentUserIdAsync();

        var telemetryEvent = MapToEvent(dto, userId);
        await _telemetryService.IngestAsync(telemetryEvent);

        return Accepted();
    }

    [HttpPost("batch")]
    public async Task<IActionResult> IngestBatch([FromBody] TelemetryBatchDto dto)
    {
        var userId = await GetCurrentUserIdAsync();

        var events = dto.Events.Select(e => MapToEvent(e, userId)).ToList();
        await _telemetryService.IngestBatchAsync(events);

        return Accepted();
    }

    private static TelemetryEvent MapToEvent(TelemetryEventDto dto, Guid? userId)
    {
        return new TelemetryEvent
        {
            EventType = Enum.TryParse<TelemetryEventType>(dto.EventType, true, out var eventType)
                ? eventType
                : TelemetryEventType.FeatureUsed,
            EventData = dto.EventData,
            DeviceFingerprint = dto.DeviceFingerprint,
            AppVersion = dto.AppVersion,
            OperatingSystem = dto.OperatingSystem,
            OccurredAt = dto.OccurredAt ?? DateTime.UtcNow,
            UserId = userId
        };
    }

    private async Task<Guid?> GetCurrentUserIdAsync()
    {
        var auth0Id = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub");

        if (string.IsNullOrEmpty(auth0Id)) return null;

        var user = await _userService.GetByAuth0IdAsync(auth0Id);
        return user?.Id;
    }
}
