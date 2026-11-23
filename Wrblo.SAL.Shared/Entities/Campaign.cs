namespace Wrblo.SAL.Shared.Entities;

public sealed class Campaign : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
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

    private void SetStatus(CampaignStatus status)
    {
        if (Status == status)
        {
            return;
        }

        if (Status == CampaignStatus.Completed)
        {
            throw new InvalidOperationException("A completed campaign cannot change status.");
        }

        Status = status;
    }
}
