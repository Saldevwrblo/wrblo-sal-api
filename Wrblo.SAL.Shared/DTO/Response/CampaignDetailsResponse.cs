using Wrblo.SAL.Shared.Entities;

namespace Wrblo.SAL.Shared.DTO.Response;

public sealed class CampaignDetailsResponse
{
    public long Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
    public decimal TotalCost { get; init; }
    public decimal TotalDonated { get; init; }
    public CampaignStatus Status { get; init; }
    public bool AcceptsDonations { get; init; }
    public IReadOnlyCollection<CampaignItemResponse> Items { get; init; } = [];
    public DateTime? CreatedOn { get; set; }
}
