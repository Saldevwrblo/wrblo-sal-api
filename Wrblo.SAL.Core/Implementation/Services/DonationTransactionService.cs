using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Wrblo.SAL.Core.Context;
using Wrblo.SAL.Core.Implementation.Repositories;
using Wrblo.SAL.Shared.DTO.Request;
using Wrblo.SAL.Shared.DTO.Response;
using Wrblo.SAL.Shared.Entities;

namespace Wrblo.SAL.Core.Implementation.Services;

public sealed class DonationTransactionService(
    IDonationRepository donationRepository,
    ICampaignRepository campaignRepository,
    AppDbContext dbContext,
    ILogger<DonationTransactionService> logger) : IDonationTransactionService
{
    private readonly ILogger<DonationTransactionService> _logger = logger;
    private const int MaxRetries = 3;
    private const int RetryDelayMs = 100;

    public async Task<DonationInitiationResponse> InitiateDonationAsync(
        string userId,
        DonationInitiationRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Validate campaign exists and accepts donations
            var campaign = await campaignRepository.GetCampaignByIdAsync(request.CampaignId, cancellationToken);
            if (campaign is null)
            {
                throw new InvalidOperationException($"Campaign with ID {request.CampaignId} not found.");
            }

            campaign.EnsureAcceptsDonations();

            // Create pending donation
            var donation = new Donation
            {
                CampaignId = request.CampaignId,
                TotalDonated = request.AmountDonated,
                Currency = request.Currency,
                PaymentProvider = "stripe", // placeholder; will be set by provider integration
                CreatedOn = DateTime.UtcNow
                // Status defaults to PaymentStatus.Pending via property initializer
            };

            await donationRepository.AddAsync(donation, cancellationToken);

            // Create user donation record
            var userDonation = new UserDonation
            {
                UserId = userId,
                DonationId = donation.Id,
                AmountDonated = request.AmountDonated,
                CreatedOn = DateTime.UtcNow
            };

            await donationRepository.AddUserDonationAsync(userDonation, cancellationToken);

            _logger.LogInformation(
                "Donation initiated: DonationId={DonationId}, UserId={UserId}, CampaignId={CampaignId}, Amount={Amount} {Currency}",
                donation.Id, userId, request.CampaignId, request.AmountDonated, request.Currency);

            return new DonationInitiationResponse
            {
                DonationId = donation.Id,
                PaymentProvider = donation.PaymentProvider,
                ProviderTransactionId = donation.ProviderTransactionId,
                CheckoutUrl = $"https://checkout.stripe.com/pay/placeholder_{donation.Id}",
                Status = donation.Status,
                ExpiresAt = DateTime.UtcNow.AddHours(1)
            };
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (System.Exception exception)
        {
            _logger.LogError(exception, "Failed to initiate donation for user {UserId}.", userId);
            throw;
        }
    }

    public async Task<Donation> ProcessSuccessAsync(
        string paymentProvider,
        string providerTransactionId,
        decimal amountDonated,
        string currency,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Idempotent: check if already processed
            var existingDonation = await donationRepository.GetDonationByProviderTransactionIdAsync(
                paymentProvider, providerTransactionId, cancellationToken);

            if (existingDonation is not null)
            {
                if (existingDonation.Status == PaymentStatus.Succeeded)
                {
                    _logger.LogInformation(
                        "Donation {DonationId} already succeeded; returning existing record.",
                        existingDonation.Id);
                    return existingDonation;
                }

                // If not yet succeeded, complete the transition
                existingDonation.ProviderTransactionId = providerTransactionId;
                existingDonation.TotalDonated = amountDonated;
            }
            else
            {
                // No donation found by provider transaction ID; this is an orphaned callback or configuration error
                _logger.LogWarning(
                    "Received success callback for unknown transaction: Provider={Provider}, TransactionId={TransactionId}",
                    paymentProvider, providerTransactionId);
                throw new InvalidOperationException(
                    $"No pending donation found for provider transaction {providerTransactionId}.");
            }

            var donation = existingDonation;

            // Update campaign total atomically with retry logic
            var retryCount = 0;
            while (retryCount < MaxRetries)
            {
                try
                {
                    // Reload campaign to get latest TotalDonated (concurrency token)
                    var campaign = await campaignRepository.GetCampaignByIdAsync(
                        donation.CampaignId, cancellationToken);
                    if (campaign is null)
                    {
                        throw new InvalidOperationException(
                            $"Campaign {donation.CampaignId} not found during payment processing.");
                    }

                    // Transition donation to succeeded
                    donation.TransitionTo(PaymentStatus.Succeeded);

                    // Update campaign total
                    campaign.TotalDonated += amountDonated;

                    // Persist both entities atomically
                    await donationRepository.UpdateAsync(donation, cancellationToken);

                    _logger.LogInformation(
                        "Donation {DonationId} succeeded; Campaign {CampaignId} total updated to {Total}.",
                        donation.Id, campaign.Id, campaign.TotalDonated);

                    return donation;
                }
                catch (DbUpdateConcurrencyException)
                {
                    retryCount++;
                    if (retryCount >= MaxRetries)
                    {
                        _logger.LogError(
                            "Failed to update campaign total after {MaxRetries} retries due to concurrency conflicts.",
                            MaxRetries);
                        throw;
                    }

                    // Exponential backoff before retry
                    await Task.Delay(RetryDelayMs * (int)Math.Pow(2, retryCount - 1), cancellationToken);
                    _logger.LogWarning(
                        "Concurrency conflict updating campaign {CampaignId}; retry {Attempt}/{MaxRetries}.",
                        donation.CampaignId, retryCount, MaxRetries);
                }
            }

            throw new InvalidOperationException("Payment processing exhausted retry attempts.");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (System.Exception exception)
        {
            _logger.LogError(
                exception,
                "Failed to process payment success: Provider={Provider}, TransactionId={TransactionId}",
                paymentProvider, providerTransactionId);
            throw;
        }
    }

    public async Task<Donation> ProcessFailureAsync(
        string paymentProvider,
        string providerTransactionId,
        string? failureReason = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Idempotent: check if already processed
            var donation = await donationRepository.GetDonationByProviderTransactionIdAsync(
                paymentProvider, providerTransactionId, cancellationToken);

            if (donation is null)
            {
                // No pending donation found; log but don't fail—provider may retry with other transactions
                _logger.LogWarning(
                    "Received failure callback for unknown transaction: Provider={Provider}, TransactionId={TransactionId}, Reason={Reason}",
                    paymentProvider, providerTransactionId, failureReason ?? "unknown");
                throw new InvalidOperationException(
                    $"No donation found for provider transaction {providerTransactionId}.");
            }

            if (donation.Status == PaymentStatus.Failed || donation.Status == PaymentStatus.Cancelled)
            {
                _logger.LogInformation(
                    "Donation {DonationId} already in terminal failure state; returning existing record.",
                    donation.Id);
                return donation;
            }

            // Transition to Failed (not Cancelled, which implies user-initiated)
            donation.ProviderTransactionId = providerTransactionId;
            donation.TransitionTo(PaymentStatus.Failed);

            await donationRepository.UpdateAsync(donation, cancellationToken);

            _logger.LogInformation(
                "Donation {DonationId} marked as failed. Reason: {Reason}",
                donation.Id, failureReason ?? "unknown");

            return donation;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (System.Exception exception)
        {
            _logger.LogError(
                exception,
                "Failed to process payment failure: Provider={Provider}, TransactionId={TransactionId}",
                paymentProvider, providerTransactionId);
            throw;
        }
    }

    public async Task<Donation> ProcessRefundAsync(
        long donationId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var donation = await donationRepository.GetDonationByIdAsync(donationId, cancellationToken);
            if (donation is null)
            {
                throw new InvalidOperationException($"Donation {donationId} not found.");
            }

            // Only succeeded donations can be refunded
            if (donation.Status != PaymentStatus.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Only succeeded donations can be refunded. Current status: {donation.Status}.");
            }

            // Update campaign total (subtract refunded amount)
            var campaign = await campaignRepository.GetCampaignByIdAsync(
                donation.CampaignId, cancellationToken);
            if (campaign is null)
            {
                throw new InvalidOperationException(
                    $"Campaign {donation.CampaignId} not found during refund processing.");
            }

            campaign.TotalDonated -= donation.TotalDonated;
            donation.TransitionTo(PaymentStatus.Refunded);

            await donationRepository.UpdateAsync(donation, cancellationToken);

            _logger.LogInformation(
                "Donation {DonationId} refunded; Campaign {CampaignId} total updated to {Total}.",
                donation.Id, campaign.Id, campaign.TotalDonated);

            return donation;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (System.Exception exception)
        {
            _logger.LogError(exception, "Failed to process refund for donation {DonationId}.", donationId);
            throw;
        }
    }
}
