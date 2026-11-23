namespace Wrblo.SAL.Shared.Entities;

public sealed class Donation : BaseEntity
{
    public long CampaignId { get; set; }
    public decimal TotalDonated { get; set; }
    public string Currency { get; set; } = string.Empty;
    public string PaymentProvider { get; set; } = string.Empty;
    public string ProviderTransactionId { get; set; } = string.Empty;
    public PaymentStatus Status { get; private set; } = PaymentStatus.Pending;

    public Campaign Campaign { get; set; } = null!;
    public ICollection<UserDonation> UserDonations { get; set; } = new List<UserDonation>();

    public void TransitionTo(PaymentStatus status)
    {
        if (!Status.CanTransitionTo(status))
        {
            throw new InvalidOperationException(
                $"A payment with status '{Status}' cannot transition to '{status}'.");
        }

        Status = status;
    }
}
