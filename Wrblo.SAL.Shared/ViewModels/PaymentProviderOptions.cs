namespace Wrblo.SAL.Shared.ViewModels;

/// <summary>
/// Configuration options for payment providers.
/// </summary>
public sealed class PaymentProviderOptions
{
    public StripeOptions? Stripe { get; set; }

    /// <summary>
    /// Supported payment provider identifiers and currencies.
    /// </summary>
    public SupportedProvidersAndCurrencies? SupportedProvidersAndCurrencies { get; set; }
}

/// <summary>
/// Stripe-specific configuration options.
/// </summary>
public sealed class StripeOptions
{
    /// <summary>
    /// Stripe Secret Key (sk_...). Required for all Stripe operations.
    /// Should be loaded from environment variables or secrets management, never hardcoded.
    /// </summary>
    public string? SecretKey { get; set; }

    /// <summary>
    /// Stripe Webhook Secret (whsec_...). Required for webhook signature validation.
    /// Should be loaded from environment variables or secrets management, never hardcoded.
    /// </summary>
    public string? WebhookSecret { get; set; }

    /// <summary>
    /// Stripe API version. Defaults to account default if not specified.
    /// Format: "2024-11-20" or similar.
    /// </summary>
    public string? ApiVersion { get; set; }
}
