using Wrblo.SAL.Shared.Utilities;

namespace Wrblo.SAL.Shared.Entities;

public sealed class CampaignItem : BaseEntity
{
    private string _description = string.Empty;

    public long CampaignId { get; set; }

    public string Description
    {
        get => _description;
        set => _description = ValidationConstants.NormalizeString(value);
    }

    public decimal Cost { get; set; }
    public int DisplayOrder { get; set; }

    public Campaign Campaign { get; set; } = null!;

    /// <summary>
    /// Validates that cost and display order are within acceptable ranges.
    /// </summary>
    public void Validate()
    {
        if (!ValidationConstants.IsValidCost(Cost))
        {
            throw new InvalidOperationException(
                $"Campaign item cost '{Cost}' must be between {ValidationConstants.MinimumCost} and {ValidationConstants.MaximumCost}.");
        }

        if (DisplayOrder < ValidationConstants.MinimumDisplayOrder)
        {
            throw new InvalidOperationException(
                $"Campaign item display order cannot be negative. Got: {DisplayOrder}");
        }
    }
}
