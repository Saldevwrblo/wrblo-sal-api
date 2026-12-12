using Wrblo.SAL.Shared.Entities;

namespace Wrblo.SAL.Shared.DTO.Response;

public sealed class DonationInitiationResponse
{
    public long DonationId { get; init; }
    public string PaymentProvider { get; init; } = string.Empty;
    public string? ProviderTransactionId { get; init; }
    public string CheckoutUrl { get; init; } = string.Empty;
    public PaymentStatus Status { get; init; }
    public DateTime? ExpiresAt { get; init; }
}
