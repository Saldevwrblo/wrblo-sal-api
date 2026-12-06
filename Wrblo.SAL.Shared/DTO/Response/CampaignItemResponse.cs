namespace Wrblo.SAL.Shared.DTO.Response;

public sealed class CampaignItemResponse
{
    public long Id { get; init; }
    public string Description { get; init; } = string.Empty;
    public decimal Cost { get; init; }
    public int DisplayOrder { get; init; }
}
