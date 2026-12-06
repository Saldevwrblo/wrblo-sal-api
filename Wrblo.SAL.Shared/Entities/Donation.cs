using Wrblo.SAL.Shared.Utilities;
using Wrblo.SAL.Shared.ViewModels;

namespace Wrblo.SAL.Shared.Entities;

public sealed class Donation : BaseEntity
{
    private string _currency = string.Empty;
    private string _paymentProvider = string.Empty;

    public long CampaignId { get; set; }
    public decimal TotalDonated { get; set; }

    public string Currency
    {
        get => _currency;
        set => _currency = string.IsNullOrWhiteSpace(value) ? string.Empty : value.ToUpperInvariant();
    }

    public string PaymentProvider
    {
        get => _paymentProvider;
        set => _paymentProvider = SupportedProvidersAndCurrencies.NormalizeProvider(value);
    }

    public string? ProviderTransactionId { get; set; }
    public PaymentStatus Status { get; private set; } = PaymentStatus.Pending;

    public Campaign Campaign { get; set; } = null!;
    public ICollection<UserDonation> UserDonations { get; set; } = new List<UserDonation>();

    /// <summary>
    /// Validates that the donation amount is positive and within acceptable limits.
    /// </summary>
    public void ValidateAmount()
    {
        if (!ValidationConstants.IsValidDonationAmount(TotalDonated))
        {
            throw new InvalidOperationException(
                $"Donation amount '{TotalDonated}' must be between {ValidationConstants.MinimumDonationAmount} and {ValidationConstants.MaximumDonationAmount}.");
        }
    }

    /// <summary>
    /// Validates that the currency is a valid ISO 4217 code.
    /// </summary>
    public void ValidateCurrency()
    {
        if (!ValidationConstants.IsValidCurrencyCode(_currency))
        {
            throw new InvalidOperationException(
                $"Currency '{_currency}' must be a valid ISO 4217 code (3 uppercase letters).");
        }
    }

    /// <summary>
    /// Validates that the payment provider identifier is in valid format.
    /// </summary>
    public void ValidateProvider()
    {
        if (!ValidationConstants.IsValidProviderIdentifier(_paymentProvider))
        {
            throw new InvalidOperationException(
                $"Payment provider '{_paymentProvider}' must be a valid identifier (lowercase alphanumeric with hyphens/underscores).");
        }
    }

    public void TransitionTo(PaymentStatus status)
    {
        if (!Status.CanTransitionTo(status))
        {
            throw new InvalidOperationException(
                $"A payment with status '{Status}' cannot transition to '{status}'.");
        }

        Status = status;
    }
}
