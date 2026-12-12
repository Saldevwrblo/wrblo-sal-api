namespace Wrblo.SAL.Shared.Utilities;

/// <summary>
/// Centralized validation rules and constants.
/// </summary>
public static class ValidationConstants
{
    // Cost and Amount Validation
    public const decimal MinimumCost = 0.01m;
    public const decimal MaximumCost = 79228162514264337593543950335m; // Max decimal value
    public const decimal MinimumDonationAmount = 0.01m;
    public const decimal MaximumDonationAmount = MaximumCost;

    // Campaign Validation
    public const int CampaignNameMinLength = 1;
    public const int CampaignNameMaxLength = 200;
    public const int CampaignDescriptionMaxLength = 4000;
    public const int MinimumCampaignItems = 1;

    // Campaign Item Validation
    public const int CampaignItemDescriptionMinLength = 1;
    public const int CampaignItemDescriptionMaxLength = 1000;
    public const int MinimumDisplayOrder = 0;
    public const int MaximumDisplayOrder = int.MaxValue;

    // Currency and Provider Validation
    public const int CurrencyCodeLength = 3; // ISO 4217 standard
    public const string CurrencyCodePattern = "^[A-Z]{3}$"; // ISO 4217: uppercase 3-letter code

    // Payment Provider Identifiers
    public static readonly string[] DefaultSupportedProviders = ["stripe"];
    public static readonly string[] DefaultSupportedCurrencies = ["USD", "EUR", "GBP", "JPY", "AUD", "CAD", "CHF", "CNY", "INR", "MXN", "SGD"];

    /// <summary>
    /// Validates that a cost is positive and within acceptable range.
    /// </summary>
    public static bool IsValidCost(decimal cost) => cost >= MinimumCost && cost <= MaximumCost;

    /// <summary>
    /// Validates that a donation amount is positive and within acceptable range.
    /// </summary>
    public static bool IsValidDonationAmount(decimal amount) => amount >= MinimumDonationAmount && amount <= MaximumDonationAmount;

    /// <summary>
    /// Validates that a currency code is a valid ISO 4217 format.
    /// </summary>
    public static bool IsValidCurrencyCode(string? code)
    {
        if (string.IsNullOrWhiteSpace(code) || code.Length != CurrencyCodeLength)
            return false;

        return System.Text.RegularExpressions.Regex.IsMatch(code, CurrencyCodePattern);
    }

    /// <summary>
    /// Validates that a provider name is non-empty and contains only alphanumeric characters.
    /// </summary>
    public static bool IsValidProviderIdentifier(string? provider)
    {
        if (string.IsNullOrWhiteSpace(provider) || provider.Length > 50)
            return false;

        return System.Text.RegularExpressions.Regex.IsMatch(provider, "^[a-z0-9_-]+$");
    }

    /// <summary>
    /// Normalizes a string by trimming whitespace and collapsing internal whitespace.
    /// </summary>
    public static string NormalizeString(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return string.Empty;

        // Trim and collapse internal whitespace
        return System.Text.RegularExpressions.Regex.Replace(input.Trim(), @"\s+", " ");
    }
}
