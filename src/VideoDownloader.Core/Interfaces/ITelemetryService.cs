namespace VideoDownloader.Core.Interfaces;

using VideoDownloader.Core.Models;

public interface ITelemetryService
{
    Task IngestAsync(TelemetryEvent telemetryEvent);
    Task IngestBatchAsync(IEnumerable<TelemetryEvent> events);
}
