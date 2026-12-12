using System.ComponentModel.DataAnnotations;

namespace Wrblo.SAL.Shared.DTO.Request;

public sealed class PaymentConfirmationRequest
{
    [Range(1, long.MaxValue)]
    public long DonationId { get; set; }

    [Required, StringLength(200, MinimumLength = 1)]
    public required string ProviderTransactionId { get; set; }
}
