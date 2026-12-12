namespace Wrblo.SAL.Shared.Entities;

public sealed class UserDonation : BaseEntity
{
    public string UserId { get; set; } = string.Empty;
    public long DonationId { get; set; }
    public decimal AmountDonated { get; set; }

    public ApplicationUser User { get; set; } = null!;
    public Donation Donation { get; set; } = null!;
}
