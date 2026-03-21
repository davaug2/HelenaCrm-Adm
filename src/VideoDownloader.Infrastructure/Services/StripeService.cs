namespace VideoDownloader.Infrastructure.Services;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Stripe;
using Stripe.Checkout;
using VideoDownloader.Core.Enums;
using VideoDownloader.Core.Interfaces;
using VideoDownloader.Infrastructure.Configuration;
using VideoDownloader.Infrastructure.Data;

public class StripeService : IStripeService
{
    private readonly IUserService _userService;
    private readonly AppDbContext _db;
    private readonly StripeSettings _settings;
    private readonly ILogger<StripeService> _logger;

    public StripeService(
        IUserService userService,
        AppDbContext db,
        IOptions<StripeSettings> settings,
        ILogger<StripeService> logger)
    {
        _userService = userService;
        _db = db;
        _settings = settings.Value;
        _logger = logger;

        StripeConfiguration.ApiKey = _settings.SecretKey;
    }

    public async Task<string> CreateCheckoutSessionAsync(Guid userId, string priceId, string successUrl, string cancelUrl)
    {
        var user = await _userService.GetByIdAsync(userId)
            ?? throw new InvalidOperationException("User not found");

        // Create or reuse Stripe customer
        string customerId;
        if (!string.IsNullOrEmpty(user.StripeCustomerId))
        {
            customerId = user.StripeCustomerId;
        }
        else
        {
            var customerService = new CustomerService();
            var customer = await customerService.CreateAsync(new CustomerCreateOptions
            {
                Email = user.Email,
                Metadata = new Dictionary<string, string>
                {
                    { "userId", userId.ToString() }
                }
            });
            customerId = customer.Id;
            await _userService.UpdateStripeInfoAsync(userId, customerId, null);
        }

        var sessionService = new SessionService();
        var session = await sessionService.CreateAsync(new SessionCreateOptions
        {
            Customer = customerId,
            PaymentMethodTypes = new List<string> { "card" },
            Mode = "subscription",
            LineItems = new List<SessionLineItemOptions>
            {
                new() { Price = priceId, Quantity = 1 }
            },
            SuccessUrl = successUrl,
            CancelUrl = cancelUrl,
            Metadata = new Dictionary<string, string>
            {
                { "userId", userId.ToString() }
            }
        });

        return session.Url;
    }

    public async Task<string> CreateCustomerPortalSessionAsync(Guid userId, string returnUrl)
    {
        var user = await _userService.GetByIdAsync(userId)
            ?? throw new InvalidOperationException("User not found");

        if (string.IsNullOrEmpty(user.StripeCustomerId))
            throw new InvalidOperationException("User has no Stripe customer");

        var portalService = new Stripe.BillingPortal.SessionService();
        var session = await portalService.CreateAsync(new Stripe.BillingPortal.SessionCreateOptions
        {
            Customer = user.StripeCustomerId,
            ReturnUrl = returnUrl
        });

        return session.Url;
    }

    public async Task HandleWebhookEventAsync(string json, string stripeSignature)
    {
        var stripeEvent = EventUtility.ConstructEvent(json, stripeSignature, _settings.WebhookSecret);

        switch (stripeEvent.Type)
        {
            case EventTypes.CheckoutSessionCompleted:
                await HandleCheckoutCompleted(stripeEvent);
                break;

            case EventTypes.CustomerSubscriptionUpdated:
                await HandleSubscriptionUpdated(stripeEvent);
                break;

            case EventTypes.CustomerSubscriptionDeleted:
                await HandleSubscriptionDeleted(stripeEvent);
                break;

            default:
                _logger.LogInformation("Unhandled Stripe event type: {EventType}", stripeEvent.Type);
                break;
        }
    }

    private async Task HandleCheckoutCompleted(Event stripeEvent)
    {
        var session = stripeEvent.Data.Object as Session;
        if (session?.Metadata.TryGetValue("userId", out var userIdStr) == true && Guid.TryParse(userIdStr, out var userId))
        {
            await _userService.UpdateStripeInfoAsync(userId, session.CustomerId, session.SubscriptionId);

            var plan = ResolvePlanFromSubscription(session.SubscriptionId);
            if (plan.HasValue)
                await _userService.UpdatePlanAsync(userId, plan.Value);
        }
    }

    private async Task HandleSubscriptionUpdated(Event stripeEvent)
    {
        var subscription = stripeEvent.Data.Object as Subscription;
        if (subscription == null) return;

        var user = await FindUserByStripeCustomerId(subscription.CustomerId);
        if (user == null) return;

        var plan = ResolvePlanFromPriceId(subscription.Items.Data.FirstOrDefault()?.Price?.Id);
        if (plan.HasValue)
            await _userService.UpdatePlanAsync(user.Id, plan.Value);
    }

    private async Task HandleSubscriptionDeleted(Event stripeEvent)
    {
        var subscription = stripeEvent.Data.Object as Subscription;
        if (subscription == null) return;

        var user = await FindUserByStripeCustomerId(subscription.CustomerId);
        if (user == null) return;

        await _userService.UpdatePlanAsync(user.Id, SubscriptionPlan.Free);
        await _userService.UpdateStripeInfoAsync(user.Id, subscription.CustomerId, null);
    }

    private async Task<Core.Models.AppUser?> FindUserByStripeCustomerId(string customerId)
    {
        return await _db.Users.FirstOrDefaultAsync(u => u.StripeCustomerId == customerId);
    }

    private SubscriptionPlan? ResolvePlanFromSubscription(string? subscriptionId)
    {
        if (string.IsNullOrEmpty(subscriptionId)) return null;

        var subscriptionService = new SubscriptionService();
        var subscription = subscriptionService.Get(subscriptionId);
        var priceId = subscription.Items.Data.FirstOrDefault()?.Price?.Id;

        return ResolvePlanFromPriceId(priceId);
    }

    private SubscriptionPlan? ResolvePlanFromPriceId(string? priceId)
    {
        if (string.IsNullOrEmpty(priceId)) return null;

        if (priceId == _settings.BasicPriceId) return SubscriptionPlan.Basic;
        if (priceId == _settings.ProPriceId) return SubscriptionPlan.Pro;
        if (priceId == _settings.EnterprisePriceId) return SubscriptionPlan.Enterprise;

        return null;
    }
}
