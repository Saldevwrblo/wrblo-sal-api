using Wrblo.SAL.Shared.Entities;

namespace Wrblo.SAL.Shared.DTO.Response;

public sealed class CampaignSummaryResponse
{
    public long Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public decimal TotalCost { get; init; }
    public decimal TotalDonated { get; init; }
    public CampaignStatus Status { get; init; }
    public bool AcceptsDonations { get; init; }
}
