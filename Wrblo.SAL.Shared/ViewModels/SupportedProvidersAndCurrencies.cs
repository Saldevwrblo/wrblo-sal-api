using Wrblo.SAL.Shared.Utilities;

namespace Wrblo.SAL.Shared.ViewModels;

/// <summary>
/// Configuration for supported payment providers and currencies.
/// Loaded from appsettings.json under "SupportedProvidersAndCurrencies" section.
/// </summary>
public sealed class SupportedProvidersAndCurrencies
{
    /// <summary>
    /// List of supported payment provider identifiers (e.g., "stripe", "paypal").
    /// </summary>
    public List<string> Providers { get; set; } = new(ValidationConstants.DefaultSupportedProviders);

    /// <summary>
    /// List of supported ISO 4217 currency codes (e.g., "USD", "EUR").
    /// </summary>
    public List<string> Currencies { get; set; } = new(ValidationConstants.DefaultSupportedCurrencies);

    /// <summary>
    /// Validates that a provider is in the supported list (case-insensitive).
    /// </summary>
    public bool IsSupportedProvider(string? provider)
    {
        if (string.IsNullOrWhiteSpace(provider))
            return false;

        return Providers.Any(p => string.Equals(p, provider, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Validates that a currency is in the supported list.
    /// </summary>
    public bool IsSupportedCurrency(string? currency)
    {
        if (string.IsNullOrWhiteSpace(currency))
            return false;

        return Currencies.Any(c => string.Equals(c, currency, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Normalizes a provider identifier to lowercase for consistency.
    /// </summary>
    public static string NormalizeProvider(string provider) => provider.ToLowerInvariant();
}
