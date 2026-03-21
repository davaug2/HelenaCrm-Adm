namespace VideoDownloader.Infrastructure.Services;

using System.Diagnostics;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VideoDownloader.Core.Interfaces;
using VideoDownloader.Infrastructure.Configuration;

public class YtDlpDownloader : IVideoDownloader
{
    private readonly DownloadSettings _settings;
    private readonly ILogger<YtDlpDownloader> _logger;

    public YtDlpDownloader(IOptions<DownloadSettings> settings, ILogger<YtDlpDownloader> logger)
    {
        _settings = settings.Value;
        _logger = logger;
    }

    public bool CanHandle(string url)
    {
        // yt-dlp supports thousands of sites, so we accept any URL
        return Uri.TryCreate(url, UriKind.Absolute, out var uri)
               && (uri.Scheme == "http" || uri.Scheme == "https");
    }

    public async Task<VideoDownloadResult> DownloadAsync(string url, string outputPath, CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(outputPath);

        var title = await GetVideoTitleAsync(url, cancellationToken);
        var safeTitle = SanitizeFileName(title ?? Guid.NewGuid().ToString());
        var outputFile = Path.Combine(outputPath, $"{safeTitle}.{_settings.OutputFormat}");

        var args = BuildDownloadArgs(url, outputFile);

        _logger.LogInformation("Starting download: {Url} -> {OutputFile}", url, outputFile);

        var result = await RunProcessAsync(_settings.YtDlpPath, args, cancellationToken);

        if (result.ExitCode != 0)
        {
            _logger.LogError("yt-dlp failed with exit code {ExitCode}: {Error}", result.ExitCode, result.StdErr);
            return new VideoDownloadResult
            {
                Success = false,
                ErrorMessage = $"yt-dlp exited with code {result.ExitCode}: {result.StdErr}"
            };
        }

        // yt-dlp may change the extension, find the actual file
        var actualFile = FindOutputFile(outputPath, safeTitle) ?? outputFile;

        return new VideoDownloadResult
        {
            Success = true,
            FilePath = actualFile,
            Title = title ?? safeTitle
        };
    }

    private string BuildDownloadArgs(string url, string outputFile)
    {
        var args = $"-f \"{_settings.Quality}\" --merge-output-format {_settings.OutputFormat} -o \"{outputFile}\" \"{url}\"";
        return args;
    }

    private async Task<string?> GetVideoTitleAsync(string url, CancellationToken cancellationToken)
    {
        try
        {
            var result = await RunProcessAsync(_settings.YtDlpPath, $"--print title --no-download \"{url}\"", cancellationToken);
            return result.ExitCode == 0 ? result.StdOut.Trim() : null;
        }
        catch
        {
            return null;
        }
    }

    private static string? FindOutputFile(string directory, string baseName)
    {
        return Directory.GetFiles(directory)
            .FirstOrDefault(f => Path.GetFileNameWithoutExtension(f) == baseName);
    }

    private static string SanitizeFileName(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var sanitized = new string(name.Where(c => !invalid.Contains(c)).ToArray());
        return sanitized.Length > 200 ? sanitized[..200] : sanitized;
    }

    private static async Task<ProcessResult> RunProcessAsync(string fileName, string arguments, CancellationToken cancellationToken)
    {
        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            }
        };

        process.Start();

        var stdOutTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var stdErrTask = process.StandardError.ReadToEndAsync(cancellationToken);

        await process.WaitForExitAsync(cancellationToken);

        return new ProcessResult
        {
            ExitCode = process.ExitCode,
            StdOut = await stdOutTask,
            StdErr = await stdErrTask
        };
    }

    private class ProcessResult
    {
        public int ExitCode { get; set; }
        public string StdOut { get; set; } = string.Empty;
        public string StdErr { get; set; } = string.Empty;
    }
}
