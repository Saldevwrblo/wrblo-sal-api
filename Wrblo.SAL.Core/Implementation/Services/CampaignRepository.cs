using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Wrblo.SAL.Core.Context;
using Wrblo.SAL.Core.Implementation.Repositories;
using Wrblo.SAL.Shared.Entities;

namespace Wrblo.SAL.Core.Implementation.Services;

public sealed class CampaignRepository(
    AppDbContext dbContext,
    ILogger<CampaignRepository> logger) : ICampaignRepository
{
    private readonly ILogger<CampaignRepository> _logger = logger;

    public async Task<Campaign?> GetActiveCampaignByIdAsync(
        long id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.Campaigns
                .Include(c => c.Items)
                .SingleOrDefaultAsync(
                    c => c.Id == id && c.Status == CampaignStatus.Active && !c.IsDeleted,
                    cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (System.Exception exception)
        {
            _logger.LogError(exception, "Failed to retrieve active campaign by ID.");
            throw;
        }
    }

    public async Task<IReadOnlyList<Campaign>> GetActiveCampaignsAsync(
        int page = 1,
        int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var skip = (page - 1) * pageSize;
            return await dbContext.Campaigns
                .Where(c => c.Status == CampaignStatus.Active && !c.IsDeleted)
                .OrderByDescending(c => c.CreatedOn)
                .Skip(skip)
                .Take(pageSize)
                .Include(c => c.Items)
                .ToListAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (System.Exception exception)
        {
            _logger.LogError(exception, "Failed to retrieve active campaigns.");
            throw;
        }
    }

    public async Task<int> GetActiveCampaignsCountAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.Campaigns
                .Where(c => c.Status == CampaignStatus.Active && !c.IsDeleted)
                .CountAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (System.Exception exception)
        {
            _logger.LogError(exception, "Failed to count active campaigns.");
            throw;
        }
    }

    public async Task<Campaign?> GetCampaignByIdAsync(
        long id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.Campaigns
                .Include(c => c.Items)
                .SingleOrDefaultAsync(c => c.Id == id && !c.IsDeleted, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (System.Exception exception)
        {
            _logger.LogError(exception, "Failed to retrieve campaign by ID.");
            throw;
        }
    }

    public async Task<IReadOnlyList<Campaign>> GetCampaignsAsync(
        int page = 1,
        int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var skip = (page - 1) * pageSize;
            return await dbContext.Campaigns
                .Where(c => !c.IsDeleted)
                .OrderByDescending(c => c.CreatedOn)
                .Skip(skip)
                .Take(pageSize)
                .Include(c => c.Items)
                .ToListAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (System.Exception exception)
        {
            _logger.LogError(exception, "Failed to retrieve campaigns.");
            throw;
        }
    }

    public async Task<int> GetCampaignsCountAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.Campaigns
                .Where(c => !c.IsDeleted)
                .CountAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (System.Exception exception)
        {
            _logger.LogError(exception, "Failed to count campaigns.");
            throw;
        }
    }

    public async Task AddAsync(Campaign campaign, CancellationToken cancellationToken = default)
    {
        try
        {
            dbContext.Campaigns.Add(campaign);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (System.Exception exception)
        {
            _logger.LogError(exception, "Failed to add campaign.");
            throw;
        }
    }

    public async Task UpdateAsync(Campaign campaign, CancellationToken cancellationToken = default)
    {
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (DbUpdateConcurrencyException exception)
        {
            _logger.LogError(exception, "Campaign concurrency conflict detected.");
            throw;
        }
        catch (System.Exception exception)
        {
            _logger.LogError(exception, "Failed to update campaign.");
            throw;
        }
    }

    public async Task<bool> DeleteAsync(long id, CancellationToken cancellationToken = default)
    {
        try
        {
            var campaign = await GetCampaignByIdAsync(id, cancellationToken);
            if (campaign is null)
            {
                return false;
            }

            campaign.IsDeleted = true;
            campaign.DeletedOn = DateTime.UtcNow;
            await UpdateAsync(campaign, cancellationToken);
            return true;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (System.Exception exception)
        {
            _logger.LogError(exception, "Failed to delete campaign.");
            throw;
        }
    }

    public async Task<CampaignItem?> GetCampaignItemByIdAsync(
        long id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.CampaignItems
                .SingleOrDefaultAsync(item => item.Id == id && !item.IsDeleted, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (System.Exception exception)
        {
            _logger.LogError(exception, "Failed to retrieve campaign item by ID.");
            throw;
        }
    }

    public async Task<IReadOnlyList<CampaignItem>> GetCampaignItemsAsync(
        long campaignId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.CampaignItems
                .Where(item => item.CampaignId == campaignId && !item.IsDeleted)
                .OrderBy(item => item.DisplayOrder)
                .ToListAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (System.Exception exception)
        {
            _logger.LogError(exception, "Failed to retrieve campaign items.");
            throw;
        }
    }

    public async Task AddCampaignItemAsync(CampaignItem item, CancellationToken cancellationToken = default)
    {
        try
        {
            dbContext.CampaignItems.Add(item);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (System.Exception exception)
        {
            _logger.LogError(exception, "Failed to add campaign item.");
            throw;
        }
    }

    public async Task UpdateCampaignItemAsync(CampaignItem item, CancellationToken cancellationToken = default)
    {
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (System.Exception exception)
        {
            _logger.LogError(exception, "Failed to update campaign item.");
            throw;
        }
    }

    public async Task<bool> DeleteCampaignItemAsync(long id, CancellationToken cancellationToken = default)
    {
        try
        {
            var item = await GetCampaignItemByIdAsync(id, cancellationToken);
            if (item is null)
            {
                return false;
            }

            item.IsDeleted = true;
            item.DeletedOn = DateTime.UtcNow;
            await UpdateCampaignItemAsync(item, cancellationToken);
            return true;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (System.Exception exception)
        {
            _logger.LogError(exception, "Failed to delete campaign item.");
            throw;
        }
    }
}
