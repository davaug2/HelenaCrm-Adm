namespace VideoDownloader.Infrastructure.Configuration;

public class StripeSettings
{
    public const string SectionName = "Stripe";

    public string SecretKey { get; set; } = string.Empty;
    public string WebhookSecret { get; set; } = string.Empty;
    public string FreePriceId { get; set; } = string.Empty;
    public string BasicPriceId { get; set; } = string.Empty;
    public string ProPriceId { get; set; } = string.Empty;
    public string EnterprisePriceId { get; set; } = string.Empty;
}
