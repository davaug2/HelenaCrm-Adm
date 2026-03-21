namespace VideoDownloader.Infrastructure.Services;

using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VideoDownloader.Core.Interfaces;
using VideoDownloader.Infrastructure.Configuration;

public class TikTokDownloader : IVideoDownloader
{
    private readonly DownloadSettings _settings;
    private readonly ILogger<TikTokDownloader> _logger;

    private static readonly string[] TikTokHosts = ["tiktok.com", "vm.tiktok.com", "vt.tiktok.com"];

    public TikTokDownloader(IOptions<DownloadSettings> settings, ILogger<TikTokDownloader> logger)
    {
        _settings = settings.Value;
        _logger = logger;
    }

    public bool CanHandle(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
            return false;

        var host = uri.Host.ToLowerInvariant();
        return TikTokHosts.Any(h => host.Contains(h));
    }

    public async Task<VideoDownloadResult> DownloadAsync(string url, string outputPath, CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(outputPath);

        var title = await GetVideoTitleAsync(url, cancellationToken);
        var safeTitle = SanitizeFileName(title ?? Guid.NewGuid().ToString());
        var outputFile = Path.Combine(outputPath, $"{safeTitle}.{_settings.OutputFormat}");

        var args = BuildTikTokArgs(url, outputFile);

        _logger.LogInformation("Starting TikTok download: {Url}", url);

        var result = await RunProcessAsync(_settings.YtDlpPath, args, cancellationToken);

        if (result.ExitCode != 0)
        {
            _logger.LogError("TikTok download failed: {Error}", result.StdErr);
            return new VideoDownloadResult
            {
                Success = false,
                ErrorMessage = $"yt-dlp exited with code {result.ExitCode}: {result.StdErr}"
            };
        }

        var actualFile = FindOutputFile(outputPath, safeTitle) ?? outputFile;

        return new VideoDownloadResult
        {
            Success = true,
            FilePath = actualFile,
            Title = title ?? safeTitle
        };
    }

    private string BuildTikTokArgs(string url, string outputFile)
    {
        var args = new List<string>
        {
            $"-o \"{outputFile}\"",
            $"--merge-output-format {_settings.OutputFormat}",
            // Prefer video without watermark
            "-f \"best[format_note*=watermark-free]/best\"",
            // Custom user-agent to avoid blocks
            "--user-agent \"Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36\"",
            // Embed metadata
            "--embed-metadata",
            // Force IPv4 (TikTok can have issues with IPv6)
            "--force-ipv4"
        };

        // Add cookies file if configured
        if (!string.IsNullOrEmpty(_settings.CookiesFile) && File.Exists(_settings.CookiesFile))
            args.Add($"--cookies \"{_settings.CookiesFile}\"");

        args.Add($"\"{url}\"");

        return string.Join(" ", args);
    }

    private async Task<string?> GetVideoTitleAsync(string url, CancellationToken cancellationToken)
    {
        try
        {
            var args = $"--print title --no-download --force-ipv4 \"{url}\"";
            var result = await RunProcessAsync(_settings.YtDlpPath, args, cancellationToken);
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
