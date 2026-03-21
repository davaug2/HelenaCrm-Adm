namespace VideoDownloader.Infrastructure.Configuration;

public class PlanLimitsSettings
{
    public const string SectionName = "PlanLimits";

    public int FreeMonthlyDownloads { get; set; } = 5;
    public int BasicMonthlyDownloads { get; set; } = 100;
    public int ProMonthlyDownloads { get; set; } = 500;
    public int EnterpriseMonthlyDownloads { get; set; } = 10000;
}
