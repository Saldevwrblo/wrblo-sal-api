using System.ComponentModel.DataAnnotations;
using Wrblo.SAL.Shared.Utilities;

namespace Wrblo.SAL.Shared.DTO.Request;

[CustomValidation(typeof(DonationInitiationRequestValidator), nameof(DonationInitiationRequestValidator.ValidateRequest))]
public sealed class DonationInitiationRequest
{
    [Range(1, long.MaxValue)]
    public long CampaignId { get; set; }

    [Range(typeof(decimal), "0.01", "79228162514264337593543950335")]
    public decimal AmountDonated { get; set; }

    [Required, StringLength(3, MinimumLength = 3)]
    public required string Currency { get; set; }
}

/// <summary>
/// Validator for DonationInitiationRequest custom business rules.
/// </summary>
public sealed class DonationInitiationRequestValidator
{
    public static ValidationResult? ValidateRequest(DonationInitiationRequest request, ValidationContext context)
    {
        if (request is null)
            return new ValidationResult("Request cannot be null.");

        // Validate amount is positive and within limits
        if (!ValidationConstants.IsValidDonationAmount(request.AmountDonated))
            return new ValidationResult(
                $"Donation amount must be between {ValidationConstants.MinimumDonationAmount} and {ValidationConstants.MaximumDonationAmount}.");

        // Validate currency is a valid ISO 4217 code
        if (!ValidationConstants.IsValidCurrencyCode(request.Currency))
            return new ValidationResult("Currency must be a valid ISO 4217 code (3 uppercase letters, e.g., USD, EUR).");

        return ValidationResult.Success;
    }
}
