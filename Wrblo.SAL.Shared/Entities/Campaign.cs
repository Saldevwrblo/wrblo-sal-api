using Wrblo.SAL.Shared.Utilities;

namespace Wrblo.SAL.Shared.Entities;

public sealed class Campaign : BaseEntity
{
    private string _name = string.Empty;
    private string? _description;

    public string Name
    {
        get => _name;
        set => _name = ValidationConstants.NormalizeString(value);
    }

    public string? Description
    {
        get => _description;
        set => _description = string.IsNullOrWhiteSpace(value) ? null : ValidationConstants.NormalizeString(value);
    }

    public decimal TotalCost { get; set; }
    public decimal TotalDonated { get; set; }
    public CampaignStatus Status { get; private set; } = CampaignStatus.Active;

    public bool AcceptsDonations => Status == CampaignStatus.Active;

    public ICollection<CampaignItem> Items { get; set; } = new List<CampaignItem>();
    public ICollection<Donation> Donations { get; set; } = new List<Donation>();

    public void Pause()
    {
        SetStatus(CampaignStatus.Paused);
    }

    public void Activate()
    {
        SetStatus(CampaignStatus.Active);
    }

    public void Complete()
    {
        SetStatus(CampaignStatus.Completed);
    }

    public void EnsureAcceptsDonations()
    {
        if (!AcceptsDonations)
        {
            throw new InvalidOperationException(
                $"Campaigns with status '{Status}' cannot accept donations.");
        }
    }

    /// <summary>
    /// Validates that campaign items are not empty and each item has valid cost and display order.
    /// </summary>
    public void ValidateItems()
    {
        if (Items is null || Items.Count == 0)
        {
            throw new InvalidOperationException("Campaign must have at least one item.");
        }

        var displayOrders = new HashSet<int>();
        foreach (var item in Items)
        {
            if (!ValidationConstants.IsValidCost(item.Cost))
            {
                throw new InvalidOperationException(
                    $"Campaign item cost '{item.Cost}' must be between {ValidationConstants.MinimumCost} and {ValidationConstants.MaximumCost}.");
            }

            if (item.DisplayOrder < ValidationConstants.MinimumDisplayOrder)
            {
                throw new InvalidOperationException(
                    $"Campaign item display order cannot be negative. Got: {item.DisplayOrder}");
            }

            if (displayOrders.Contains(item.DisplayOrder))
            {
                throw new InvalidOperationException(
                    $"Campaign items must have unique display orders. Duplicate: {item.DisplayOrder}");
            }

            displayOrders.Add(item.DisplayOrder);
        }

        // Validate TotalCost matches sum of items
        var calculatedTotal = Items.Sum(i => i.Cost);
        if (calculatedTotal != TotalCost)
        {
            throw new InvalidOperationException(
                $"Campaign TotalCost ({TotalCost}) does not match sum of items ({calculatedTotal}).");
        }
    }

    /// <summary>
    /// Checks if a transition to a target status is allowed.
    /// Rules: Completed → anything is forbidden. Otherwise transitions are allowed.
    /// </summary>
    public bool CanTransitionTo(CampaignStatus targetStatus)
    {
        if (Status == CampaignStatus.Completed)
            return false;

        return true;
    }

    private void SetStatus(CampaignStatus status)
    {
        if (Status == status)
        {
            return;
        }

        if (!CanTransitionTo(status))
        {
            throw new InvalidOperationException("A completed campaign cannot change status.");
        }

        Status = status;
    }
}
