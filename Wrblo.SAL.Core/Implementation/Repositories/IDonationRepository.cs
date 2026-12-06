using Wrblo.SAL.Shared.Entities;

namespace Wrblo.SAL.Core.Implementation.Repositories;

public interface IDonationRepository
{
    // Individual retrieval
    Task<Donation?> GetDonationByIdAsync(long id, CancellationToken cancellationToken = default);
    Task<Donation?> GetDonationByProviderTransactionIdAsync(
        string paymentProvider,
        string providerTransactionId,
        CancellationToken cancellationToken = default);

    // User donation history
    Task<IReadOnlyList<Donation>> GetDonationsByUserIdAsync(
        string userId,
        int page = 1,
        int pageSize = 10,
        CancellationToken cancellationToken = default);
    Task<int> GetDonationCountByUserIdAsync(string userId, CancellationToken cancellationToken = default);

    // Campaign donations
    Task<IReadOnlyList<Donation>> GetDonationsByCampaignIdAsync(
        long campaignId,
        int page = 1,
        int pageSize = 10,
        CancellationToken cancellationToken = default);
    Task<int> GetDonationCountByCampaignIdAsync(long campaignId, CancellationToken cancellationToken = default);

    // User + Campaign specific
    Task<Donation?> GetDonationByUserAndCampaignAsync(
        string userId,
        long campaignId,
        CancellationToken cancellationToken = default);

    // Persistence
    Task AddAsync(Donation donation, CancellationToken cancellationToken = default);
    Task UpdateAsync(Donation donation, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(long id, CancellationToken cancellationToken = default);

    // User donations
    Task AddUserDonationAsync(UserDonation userDonation, CancellationToken cancellationToken = default);
    Task<UserDonation?> GetUserDonationByDonationIdAsync(long donationId, CancellationToken cancellationToken = default);
}
