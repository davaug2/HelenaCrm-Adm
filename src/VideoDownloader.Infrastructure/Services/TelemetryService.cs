namespace VideoDownloader.Infrastructure.Services;

using VideoDownloader.Core.Interfaces;
using VideoDownloader.Core.Models;
using VideoDownloader.Infrastructure.Data;

public class TelemetryService : ITelemetryService
{
    private readonly AppDbContext _db;

    public TelemetryService(AppDbContext db)
    {
        _db = db;
    }

    public async Task IngestAsync(TelemetryEvent telemetryEvent)
    {
        telemetryEvent.ReceivedAt = DateTime.UtcNow;
        _db.TelemetryEvents.Add(telemetryEvent);
        await _db.SaveChangesAsync();
    }

    public async Task IngestBatchAsync(IEnumerable<TelemetryEvent> events)
    {
        var now = DateTime.UtcNow;
        foreach (var evt in events)
        {
            evt.ReceivedAt = now;
            _db.TelemetryEvents.Add(evt);
        }
        await _db.SaveChangesAsync();
    }
}
