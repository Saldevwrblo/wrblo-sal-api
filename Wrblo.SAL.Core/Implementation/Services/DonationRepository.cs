using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Wrblo.SAL.Core.Context;
using Wrblo.SAL.Core.Implementation.Repositories;
using Wrblo.SAL.Shared.Entities;

namespace Wrblo.SAL.Core.Implementation.Services;

public sealed class DonationRepository(
    AppDbContext dbContext,
    ILogger<DonationRepository> logger) : IDonationRepository
{
    private readonly ILogger<DonationRepository> _logger = logger;

    public async Task<Donation?> GetDonationByIdAsync(
        long id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.Donations
                .Include(d => d.Campaign)
                .Include(d => d.UserDonations)
                .SingleOrDefaultAsync(d => d.Id == id && !d.IsDeleted, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (System.Exception exception)
        {
            _logger.LogError(exception, "Failed to retrieve donation by ID.");
            throw;
        }
    }

    public async Task<Donation?> GetDonationByProviderTransactionIdAsync(
        string paymentProvider,
        string providerTransactionId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.Donations
                .Include(d => d.Campaign)
                .Include(d => d.UserDonations)
                .SingleOrDefaultAsync(
                    d => d.PaymentProvider == paymentProvider &&
                         d.ProviderTransactionId == providerTransactionId &&
                         !d.IsDeleted,
                    cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (System.Exception exception)
        {
            _logger.LogError(exception, "Failed to retrieve donation by provider transaction ID.");
            throw;
        }
    }

    public async Task<IReadOnlyList<Donation>> GetDonationsByUserIdAsync(
        string userId,
        int page = 1,
        int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var skip = (page - 1) * pageSize;
            return await dbContext.Donations
                .Where(d => d.UserDonations.Any(ud => ud.UserId == userId) && !d.IsDeleted)
                .OrderByDescending(d => d.CreatedOn)
                .Skip(skip)
                .Take(pageSize)
                .Include(d => d.Campaign)
                .Include(d => d.UserDonations)
                .ToListAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (System.Exception exception)
        {
            _logger.LogError(exception, "Failed to retrieve donations by user ID.");
            throw;
        }
    }

    public async Task<int> GetDonationCountByUserIdAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.Donations
                .Where(d => d.UserDonations.Any(ud => ud.UserId == userId) && !d.IsDeleted)
                .CountAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (System.Exception exception)
        {
            _logger.LogError(exception, "Failed to count donations by user ID.");
            throw;
        }
    }

    public async Task<IReadOnlyList<Donation>> GetDonationsByCampaignIdAsync(
        long campaignId,
        int page = 1,
        int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var skip = (page - 1) * pageSize;
            return await dbContext.Donations
                .Where(d => d.CampaignId == campaignId && !d.IsDeleted)
                .OrderByDescending(d => d.CreatedOn)
                .Skip(skip)
                .Take(pageSize)
                .Include(d => d.UserDonations)
                .ToListAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (System.Exception exception)
        {
            _logger.LogError(exception, "Failed to retrieve donations by campaign ID.");
            throw;
        }
    }

    public async Task<int> GetDonationCountByCampaignIdAsync(
        long campaignId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.Donations
                .Where(d => d.CampaignId == campaignId && !d.IsDeleted)
                .CountAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (System.Exception exception)
        {
            _logger.LogError(exception, "Failed to count donations by campaign ID.");
            throw;
        }
    }

    public async Task<Donation?> GetDonationByUserAndCampaignAsync(
        string userId,
        long campaignId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.Donations
                .Include(d => d.Campaign)
                .Include(d => d.UserDonations)
                .FirstOrDefaultAsync(
                    d => d.CampaignId == campaignId &&
                         d.UserDonations.Any(ud => ud.UserId == userId) &&
                         !d.IsDeleted,
                    cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (System.Exception exception)
        {
            _logger.LogError(exception, "Failed to retrieve donation by user and campaign.");
            throw;
        }
    }

    public async Task AddAsync(Donation donation, CancellationToken cancellationToken = default)
    {
        try
        {
            dbContext.Donations.Add(donation);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (System.Exception exception)
        {
            _logger.LogError(exception, "Failed to add donation.");
            throw;
        }
    }

    public async Task UpdateAsync(Donation donation, CancellationToken cancellationToken = default)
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
            _logger.LogError(exception, "Donation concurrency conflict detected (Campaign.TotalDonated).");
            throw;
        }
        catch (System.Exception exception)
        {
            _logger.LogError(exception, "Failed to update donation.");
            throw;
        }
    }

    public async Task<bool> DeleteAsync(long id, CancellationToken cancellationToken = default)
    {
        try
        {
            var donation = await GetDonationByIdAsync(id, cancellationToken);
            if (donation is null)
            {
                return false;
            }

            donation.IsDeleted = true;
            donation.DeletedOn = DateTime.UtcNow;
            await UpdateAsync(donation, cancellationToken);
            return true;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (System.Exception exception)
        {
            _logger.LogError(exception, "Failed to delete donation.");
            throw;
        }
    }

    public async Task AddUserDonationAsync(
        UserDonation userDonation,
        CancellationToken cancellationToken = default)
    {
        try
        {
            dbContext.UserDonations.Add(userDonation);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (DbUpdateException exception)
        {
            _logger.LogError(exception, "Failed to add user donation (may violate unique constraint on DonationId).");
            throw;
        }
        catch (System.Exception exception)
        {
            _logger.LogError(exception, "Failed to add user donation.");
            throw;
        }
    }

    public async Task<UserDonation?> GetUserDonationByDonationIdAsync(
        long donationId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.UserDonations
                .Include(ud => ud.User)
                .Include(ud => ud.Donation)
                .SingleOrDefaultAsync(ud => ud.DonationId == donationId && !ud.IsDeleted, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (System.Exception exception)
        {
            _logger.LogError(exception, "Failed to retrieve user donation by donation ID.");
            throw;
        }
    }
}
