using Wrblo.SAL.Shared.Entities;

namespace Wrblo.SAL.Shared.DTO.Response;

public sealed class DonationResponse
{
    public long DonationId { get; init; }
    public long CampaignId { get; init; }
    public string CampaignName { get; init; } = string.Empty;
    public decimal AmountDonated { get; init; }
    public string Currency { get; init; } = string.Empty;
    public PaymentStatus Status { get; init; }
    public string? ProviderTransactionId { get; init; }
    public DateTime CreatedOn { get; init; }
}
