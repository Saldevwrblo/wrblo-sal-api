namespace Wrblo.SAL.Shared.DTO.Response;

public sealed class CampaignListResponse
{
    public IReadOnlyCollection<CampaignSummaryResponse> Campaigns { get; init; } = [];
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int TotalCount { get; init; }
}
