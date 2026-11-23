namespace Wrblo.SAL.Shared.Entities;

public sealed class CampaignItem : BaseEntity
{
    public long CampaignId { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Cost { get; set; }
    public int DisplayOrder { get; set; }

    public Campaign Campaign { get; set; } = null!;
}
