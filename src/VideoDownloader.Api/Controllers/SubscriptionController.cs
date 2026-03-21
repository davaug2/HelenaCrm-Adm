namespace VideoDownloader.Api.Controllers;

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VideoDownloader.Api.DTOs;
using VideoDownloader.Core.Interfaces;

[ApiController]
[Route("api/[controller]")]
public class SubscriptionController : ControllerBase
{
    private readonly IStripeService _stripeService;
    private readonly IUserService _userService;

    public SubscriptionController(IStripeService stripeService, IUserService userService)
    {
        _stripeService = stripeService;
        _userService = userService;
    }

    [Authorize]
    [HttpPost("checkout")]
    public async Task<ActionResult<object>> CreateCheckout([FromBody] CreateCheckoutDto dto)
    {
        var user = await GetCurrentUserAsync();
        if (user == null) return Unauthorized();

        var url = await _stripeService.CreateCheckoutSessionAsync(user.Id, dto.PriceId, dto.SuccessUrl, dto.CancelUrl);
        return Ok(new { url });
    }

    [Authorize]
    [HttpPost("portal")]
    public async Task<ActionResult<object>> CreatePortal([FromBody] CreatePortalDto dto)
    {
        var user = await GetCurrentUserAsync();
        if (user == null) return Unauthorized();

        var url = await _stripeService.CreateCustomerPortalSessionAsync(user.Id, dto.ReturnUrl);
        return Ok(new { url });
    }

    [HttpPost("webhook")]
    [AllowAnonymous]
    public async Task<IActionResult> Webhook()
    {
        var json = await new StreamReader(HttpContext.Request.Body).ReadToEndAsync();
        var signature = Request.Headers["Stripe-Signature"].ToString();

        await _stripeService.HandleWebhookEventAsync(json, signature);
        return Ok();
    }

    private async Task<Core.Models.AppUser?> GetCurrentUserAsync()
    {
        var auth0Id = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub");

        if (string.IsNullOrEmpty(auth0Id)) return null;
        return await _userService.GetByAuth0IdAsync(auth0Id);
    }
}
