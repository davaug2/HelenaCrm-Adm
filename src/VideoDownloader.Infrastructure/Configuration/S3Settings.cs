namespace VideoDownloader.Infrastructure.Configuration;

public class S3Settings
{
    public const string SectionName = "S3";

    public string BucketName { get; set; } = "video-downloads";
    public string Region { get; set; } = "us-east-1";
    public string? ServiceUrl { get; set; }
    public bool ForcePathStyle { get; set; } = false;
    public string? AccessKey { get; set; }
    public string? SecretKey { get; set; }
}
