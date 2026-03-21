namespace VideoDownloader.Infrastructure.Data;

using Microsoft.EntityFrameworkCore;
using VideoDownloader.Core.Models;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<UserDevice> Devices => Set<UserDevice>();
    public DbSet<DownloadRecord> DownloadRecords => Set<DownloadRecord>();
    public DbSet<TelemetryEvent> TelemetryEvents => Set<TelemetryEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AppUser>(entity =>
        {
            entity.ToTable("users");
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.Auth0Id).IsUnique();
            entity.HasIndex(e => e.Email);
            entity.HasIndex(e => e.StripeCustomerId).IsUnique().HasFilter("\"StripeCustomerId\" IS NOT NULL");
            entity.Property(e => e.Plan).HasConversion<string>();
        });

        modelBuilder.Entity<UserDevice>(entity =>
        {
            entity.ToTable("devices");
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.DeviceFingerprint);
            entity.HasIndex(e => new { e.UserId, e.DeviceFingerprint }).IsUnique();
            entity.HasOne(e => e.User).WithMany(u => u.Devices).HasForeignKey(e => e.UserId);
        });

        modelBuilder.Entity<DownloadRecord>(entity =>
        {
            entity.ToTable("download_records");
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.DeviceFingerprint);
            entity.HasIndex(e => e.DownloadedAt);
            entity.HasIndex(e => new { e.UserId, e.DownloadedAt });
            entity.Property(e => e.Source).HasConversion<string>();
            entity.HasOne(e => e.User).WithMany(u => u.DownloadRecords).HasForeignKey(e => e.UserId);
        });

        modelBuilder.Entity<TelemetryEvent>(entity =>
        {
            entity.ToTable("telemetry_events");
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.DeviceFingerprint);
            entity.HasIndex(e => e.OccurredAt);
            entity.HasIndex(e => e.EventType);
            entity.Property(e => e.EventType).HasConversion<string>();
            entity.HasOne(e => e.User).WithMany().HasForeignKey(e => e.UserId);
        });
    }
}
