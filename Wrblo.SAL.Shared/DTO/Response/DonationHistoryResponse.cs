namespace Wrblo.SAL.Shared.DTO.Response;

public sealed class DonationHistoryResponse
{
    public IReadOnlyCollection<DonationResponse> Donations { get; init; } = [];
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int TotalCount { get; init; }
}
