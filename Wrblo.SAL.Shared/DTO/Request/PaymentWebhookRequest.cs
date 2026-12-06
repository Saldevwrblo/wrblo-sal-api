using System.ComponentModel.DataAnnotations;
using Wrblo.SAL.Shared.Entities;

namespace Wrblo.SAL.Shared.DTO.Request;

public sealed class PaymentWebhookRequest
{
    [Required, StringLength(100, MinimumLength = 1)]
    public required string EventId { get; set; }

    [Required, StringLength(50, MinimumLength = 1)]
    public required string PaymentProvider { get; set; }

    [Required, StringLength(200, MinimumLength = 1)]
    public required string ProviderTransactionId { get; set; }

    [Range(typeof(decimal), "0.01", "79228162514264337593543950335")]
    public decimal AmountDonated { get; set; }

    [Required, StringLength(3, MinimumLength = 3)]
    public required string Currency { get; set; }

    public PaymentStatus Status { get; set; }

    [Required]
    public required string Signature { get; set; }
}
