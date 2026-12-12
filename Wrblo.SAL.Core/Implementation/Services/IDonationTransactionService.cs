using Wrblo.SAL.Shared.DTO.Request;
using Wrblo.SAL.Shared.DTO.Response;
using Wrblo.SAL.Shared.Entities;

namespace Wrblo.SAL.Core.Implementation.Services;

/// <summary>
/// Orchestrates donation payment workflows including initiation, success/failure processing, and idempotent callback handling.
/// </summary>
public interface IDonationTransactionService
{
    /// <summary>
    /// Initiates a donation by creating a pending payment record and associating user contribution.
    /// </summary>
    /// <param name="userId">User initiating donation</param>
    /// <param name="request">Campaign ID, amount, and currency</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Pending donation with checkout URL and provider details</returns>
    Task<DonationInitiationResponse> InitiateDonationAsync(
        string userId,
        DonationInitiationRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Processes a successful payment callback, updating Campaign.TotalDonated atomically and marking donation as Succeeded.
    /// Idempotent: retrying with same ProviderTransactionId is safe.
    /// </summary>
    /// <param name="paymentProvider">Payment provider identifier (e.g., "stripe")</param>
    /// <param name="providerTransactionId">Unique transaction ID from provider</param>
    /// <param name="amountDonated">Actual amount paid (may differ from initial request)</param>
    /// <param name="currency">Currency of transaction</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Updated donation record</returns>
    Task<Donation> ProcessSuccessAsync(
        string paymentProvider,
        string providerTransactionId,
        decimal amountDonated,
        string currency,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Processes a failed or cancelled payment callback, marking donation as Failed/Cancelled.
    /// Idempotent: retrying with same ProviderTransactionId is safe.
    /// </summary>
    /// <param name="paymentProvider">Payment provider identifier</param>
    /// <param name="providerTransactionId">Unique transaction ID from provider</param>
    /// <param name="failureReason">Reason for failure (optional)</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Updated donation record</returns>
    Task<Donation> ProcessFailureAsync(
        string paymentProvider,
        string providerTransactionId,
        string? failureReason = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Processes a refund request, transitioning successful payments to Refunded status.
    /// </summary>
    /// <param name="donationId">Donation to refund</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Updated donation record with Refunded status</returns>
    Task<Donation> ProcessRefundAsync(
        long donationId,
        CancellationToken cancellationToken = default);
}
