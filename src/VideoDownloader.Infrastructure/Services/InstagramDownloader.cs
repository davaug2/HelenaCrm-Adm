namespace VideoDownloader.Infrastructure.Services;

using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VideoDownloader.Core.Interfaces;
using VideoDownloader.Infrastructure.Configuration;

public class InstagramDownloader : IVideoDownloader
{
    private readonly DownloadSettings _settings;
    private readonly ILogger<InstagramDownloader> _logger;

    private static readonly string[] InstagramHosts = ["instagram.com", "www.instagram.com"];

    public InstagramDownloader(IOptions<DownloadSettings> settings, ILogger<InstagramDownloader> logger)
    {
        _settings = settings.Value;
        _logger = logger;
    }

    public bool CanHandle(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
            return false;

        var host = uri.Host.ToLowerInvariant();
        return InstagramHosts.Any(h => host.Contains(h));
    }

    public async Task<VideoDownloadResult> DownloadAsync(string url, string outputPath, CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(outputPath);

        // Normalize Instagram URL (remove query params that can cause issues)
        var normalizedUrl = NormalizeInstagramUrl(url);

        var title = await GetVideoTitleAsync(normalizedUrl, cancellationToken);
        var safeTitle = SanitizeFileName(title ?? Guid.NewGuid().ToString());
        var outputFile = Path.Combine(outputPath, $"{safeTitle}.{_settings.OutputFormat}");

        var args = BuildInstagramArgs(normalizedUrl, outputFile);

        _logger.LogInformation("Starting Instagram download: {Url}", normalizedUrl);

        var result = await RunProcessAsync(_settings.YtDlpPath, args, cancellationToken);

        if (result.ExitCode != 0)
        {
            _logger.LogError("Instagram download failed: {Error}", result.StdErr);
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

    private string BuildInstagramArgs(string url, string outputFile)
    {
        var args = new List<string>
        {
            $"-o \"{outputFile}\"",
            $"--merge-output-format {_settings.OutputFormat}",
            "-f \"best\"",
            // Instagram requires proper user-agent
            "--user-agent \"Mozilla/5.0 (iPhone; CPU iPhone OS 17_0 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/17.0 Mobile/15E148 Safari/604.1\"",
            // Embed metadata
            "--embed-metadata",
            // Handle stories and reels that may require login
            "--no-check-certificates"
        };

        // Cookies are essential for Instagram (private profiles, stories, etc.)
        if (!string.IsNullOrEmpty(_settings.CookiesFile) && File.Exists(_settings.CookiesFile))
        {
            args.Add($"--cookies \"{_settings.CookiesFile}\"");
        }
        else if (!string.IsNullOrEmpty(_settings.InstagramSessionId))
        {
            // Alternative: use session ID directly via cookie header
            args.Add($"--add-header \"Cookie:sessionid={_settings.InstagramSessionId}\"");
        }
        else
        {
            _logger.LogWarning("No Instagram cookies or session ID configured. Private content will not be accessible.");
        }

        args.Add($"\"{url}\"");

        return string.Join(" ", args);
    }

    private static string NormalizeInstagramUrl(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
            return url;

        // Keep only the path, remove tracking params
        return $"{uri.Scheme}://{uri.Host}{uri.AbsolutePath}";
    }

    private async Task<string?> GetVideoTitleAsync(string url, CancellationToken cancellationToken)
    {
        try
        {
            var cookieArgs = "";
            if (!string.IsNullOrEmpty(_settings.CookiesFile) && File.Exists(_settings.CookiesFile))
                cookieArgs = $"--cookies \"{_settings.CookiesFile}\"";
            else if (!string.IsNullOrEmpty(_settings.InstagramSessionId))
                cookieArgs = $"--add-header \"Cookie:sessionid={_settings.InstagramSessionId}\"";

            var args = $"--print title --no-download {cookieArgs} \"{url}\"";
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
