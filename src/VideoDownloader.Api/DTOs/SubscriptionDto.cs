namespace VideoDownloader.Api.DTOs;

using System.ComponentModel.DataAnnotations;

public class CreateCheckoutDto
{
    [Required]
    public string PriceId { get; set; } = string.Empty;

    [Required]
    public string SuccessUrl { get; set; } = string.Empty;

    [Required]
    public string CancelUrl { get; set; } = string.Empty;
}

public class CreatePortalDto
{
    [Required]
    public string ReturnUrl { get; set; } = string.Empty;
}
