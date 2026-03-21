namespace VideoDownloader.Api.Controllers;

using Microsoft.AspNetCore.Mvc;
using VideoDownloader.Api.DTOs;
using VideoDownloader.Core.Interfaces;
using VideoDownloader.Core.Models;
using VideoDownloader.Infrastructure.Services;

[ApiController]
[Route("api/[controller]")]
public class DownloadsController : ControllerBase
{
    private readonly IDownloadQueueService _queueService;
    private readonly IStorageService _storageService;

    public DownloadsController(IDownloadQueueService queueService, IStorageService storageService)
    {
        _queueService = queueService;
        _storageService = storageService;
    }

    [HttpPost]
    public async Task<ActionResult<DownloadResponseDto>> RequestDownload([FromBody] DownloadRequestDto dto)
    {
        var source = VideoSourceDetector.Detect(dto.Url);

        var request = new DownloadRequest
        {
            Url = dto.Url,
            Source = source
        };

        await _queueService.EnqueueAsync(request);

        return Accepted(ToDto(request));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<DownloadResponseDto>> GetStatus(Guid id)
    {
        var request = await _queueService.GetByIdAsync(id);
        if (request == null)
            return NotFound();

        return Ok(ToDto(request));
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<DownloadResponseDto>>> GetAll()
    {
        var requests = await _queueService.GetAllAsync();
        return Ok(requests.Select(ToDto));
    }

    [HttpGet("{id:guid}/presigned-url")]
    public async Task<ActionResult<object>> GetPresignedUrl(Guid id, [FromQuery] int expirationMinutes = 60)
    {
        var request = await _queueService.GetByIdAsync(id);
        if (request == null)
            return NotFound();

        if (request.S3Key == null)
            return BadRequest(new { message = "Download not completed yet" });

        var url = await _storageService.GetPresignedUrlAsync(request.S3Key, TimeSpan.FromMinutes(expirationMinutes));

        return Ok(new { url, expiresInMinutes = expirationMinutes });
    }

    private static DownloadResponseDto ToDto(DownloadRequest request) => new()
    {
        Id = request.Id,
        Url = request.Url,
        Source = request.Source.ToString(),
        Status = request.Status.ToString(),
        Title = request.Title,
        S3Url = request.S3Url,
        ErrorMessage = request.ErrorMessage,
        FileSizeBytes = request.FileSizeBytes,
        CreatedAt = request.CreatedAt,
        CompletedAt = request.CompletedAt
    };
}
