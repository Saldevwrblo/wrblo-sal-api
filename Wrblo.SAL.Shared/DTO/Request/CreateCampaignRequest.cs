using System.ComponentModel.DataAnnotations;

namespace Wrblo.SAL.Shared.DTO.Request;

[CustomValidation(typeof(CreateCampaignRequestValidator), nameof(CreateCampaignRequestValidator.ValidateRequest))]
public sealed class CreateCampaignRequest
{
    [Required, StringLength(200, MinimumLength = 1)]
    public required string Name { get; set; }

    [StringLength(4000)]
    public string? Description { get; set; }

    [MinLength(1)]
    public List<CampaignItemRequest> Items { get; set; } = [];
}

/// <summary>
/// Validator for CreateCampaignRequest custom business rules.
/// </summary>
public sealed class CreateCampaignRequestValidator
{
    public static ValidationResult? ValidateRequest(CreateCampaignRequest request, ValidationContext context)
    {
        if (request is null)
            return new ValidationResult("Request cannot be null.");

        // Validate that at least one item exists
        if (request.Items is null || request.Items.Count == 0)
            return new ValidationResult("Campaign must have at least one item.");

        // Validate that total cost would be positive
        decimal totalCost = 0;
        foreach (var item in request.Items)
        {
            if (item is null)
                return new ValidationResult("Campaign item cannot be null.");

            totalCost += item.Cost;
        }

        if (totalCost <= 0)
            return new ValidationResult("Campaign total cost must be positive.");

        return ValidationResult.Success;
    }
}
