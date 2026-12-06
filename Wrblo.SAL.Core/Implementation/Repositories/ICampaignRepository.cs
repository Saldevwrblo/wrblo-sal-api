using Wrblo.SAL.Shared.Entities;

namespace Wrblo.SAL.Core.Implementation.Repositories;

public interface ICampaignRepository
{
    // Public reads
    Task<Campaign?> GetActiveCampaignByIdAsync(long id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Campaign>> GetActiveCampaignsAsync(int page = 1, int pageSize = 10, CancellationToken cancellationToken = default);
    Task<int> GetActiveCampaignsCountAsync(CancellationToken cancellationToken = default);

    // Admin CRUD
    Task<Campaign?> GetCampaignByIdAsync(long id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Campaign>> GetCampaignsAsync(int page = 1, int pageSize = 10, CancellationToken cancellationToken = default);
    Task<int> GetCampaignsCountAsync(CancellationToken cancellationToken = default);
    Task AddAsync(Campaign campaign, CancellationToken cancellationToken = default);
    Task UpdateAsync(Campaign campaign, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(long id, CancellationToken cancellationToken = default);

    // Campaign items
    Task<CampaignItem?> GetCampaignItemByIdAsync(long id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CampaignItem>> GetCampaignItemsAsync(long campaignId, CancellationToken cancellationToken = default);
    Task AddCampaignItemAsync(CampaignItem item, CancellationToken cancellationToken = default);
    Task UpdateCampaignItemAsync(CampaignItem item, CancellationToken cancellationToken = default);
    Task<bool> DeleteCampaignItemAsync(long id, CancellationToken cancellationToken = default);
}
