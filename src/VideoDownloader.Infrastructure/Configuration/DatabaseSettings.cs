namespace VideoDownloader.Infrastructure.Configuration;

public class DatabaseSettings
{
    public const string SectionName = "Database";

    public string ConnectionString { get; set; } = "Host=localhost;Database=videodownloader;Username=postgres;Password=postgres";
}
