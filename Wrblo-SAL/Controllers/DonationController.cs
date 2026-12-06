using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wrblo.SAL.Core.Implementation.Payment;
using Wrblo.SAL.Core.Implementation.Repositories;
using Wrblo.SAL.Core.Implementation.Services;
using Wrblo.SAL.Shared.DTO.Request;
using Wrblo.SAL.Shared.DTO.Response;
using Wrblo.SAL.Shared.ViewModels;

namespace Wrblo_SAL.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class DonationController(
    IDonationTransactionService donationTransactionService,
    IDonationRepository donationRepository,
    IPaymentProviderFactory paymentProviderFactory,
    ILogger<DonationController> logger) : ControllerBase
{
    /// <summary>
    /// Initiate a donation for a campaign (authenticated users only).
    /// Creates a pending payment record and returns checkout URL.
    /// </summary>
    [Authorize(Policy = "UserOrAdmin")]
    [HttpPost("initiate")]
    public async Task<IActionResult> InitiateDonation(
        DonationInitiationRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
            {
                return Unauthorized(ApiResponse<object>.Unauthorized("The access token does not contain a user identifier."));
            }

            var response = await donationTransactionService.InitiateDonationAsync(userId, request, cancellationToken);

            return CreatedAtAction(nameof(GetDonation), new { id = response.DonationId }, ApiResponse<DonationInitiationResponse>.Success(response));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<object>.BadRequest(ex.Message));
        }
        catch (System.Exception exception)
        {
            logger.LogError(exception, "Failed to initiate donation for user {UserId}.", User.FindFirstValue(ClaimTypes.NameIdentifier));
            return StatusCode(
                ApiResponseCode.InternalServerError,
                ApiResponse<object>.Fail("Failed to initiate donation."));
        }
    }

    /// <summary>
    /// Get authenticated user's donation history (paginated).
    /// </summary>
    [Authorize(Policy = "UserOrAdmin")]
    [HttpGet("history")]
    public async Task<IActionResult> GetDonationHistory(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
            {
                return Unauthorized(ApiResponse<object>.Unauthorized("The access token does not contain a user identifier."));
            }

            var donations = await donationRepository.GetDonationsByUserIdAsync(userId, page, pageSize, cancellationToken);
            var totalCount = await donationRepository.GetDonationCountByUserIdAsync(userId, cancellationToken);

            var donationResponses = donations
                .Select(d => new DonationResponse
                {
                    DonationId = d.Id,
                    CampaignId = d.CampaignId,
                    CampaignName = d.Campaign?.Name ?? "Unknown Campaign",
                    AmountDonated = d.TotalDonated,
                    Currency = d.Currency,
                    Status = d.Status,
                    ProviderTransactionId = d.ProviderTransactionId,
                    CreatedOn = d.CreatedOn ?? DateTime.UtcNow
                })
                .ToList();

            var response = new DonationHistoryResponse
            {
                Donations = donationResponses.AsReadOnly(),
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount
            };

            return Ok(ApiResponse<DonationHistoryResponse>.Success(response));
        }
        catch (System.Exception exception)
        {
            logger.LogError(exception, "Failed to retrieve donation history for user {UserId}.", User.FindFirstValue(ClaimTypes.NameIdentifier));
            return StatusCode(
                ApiResponseCode.InternalServerError,
                ApiResponse<object>.Fail("Failed to retrieve donation history."));
        }
    }

    /// <summary>
    /// Get single donation details (authenticated users only).
    /// User can only view their own donations; admins can view any.
    /// </summary>
    [Authorize(Policy = "UserOrAdmin")]
    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetDonation(
        long id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
            {
                return Unauthorized(ApiResponse<object>.Unauthorized("The access token does not contain a user identifier."));
            }

            var donation = await donationRepository.GetDonationByIdAsync(id, cancellationToken);
            if (donation is null)
            {
                return NotFound(ApiResponse<object>.NotFound("Donation not found."));
            }

            // Check ownership: users can only view their own donations
            var userDonation = donation.UserDonations.FirstOrDefault(ud => ud.UserId == userId);
            if (userDonation is null && !User.IsInRole("Admin") && !User.IsInRole("SuperAdmin"))
            {
                return Forbid();
            }

            var response = new DonationResponse
            {
                DonationId = donation.Id,
                CampaignId = donation.CampaignId,
                CampaignName = donation.Campaign?.Name ?? "Unknown Campaign",
                AmountDonated = donation.TotalDonated,
                Currency = donation.Currency,
                Status = donation.Status,
                ProviderTransactionId = donation.ProviderTransactionId,
                CreatedOn = donation.CreatedOn ?? DateTime.UtcNow
            };

            return Ok(ApiResponse<DonationResponse>.Success(response));
        }
        catch (System.Exception exception)
        {
            logger.LogError(exception, "Failed to retrieve donation {DonationId}.", id);
            return StatusCode(
                ApiResponseCode.InternalServerError,
                ApiResponse<object>.Fail("Failed to retrieve donation."));
        }
    }

    /// <summary>
    /// Process Stripe webhook callback (payment success/failure).
    /// Idempotent: can be safely retried.
    /// </summary>
    [AllowAnonymous]
    [HttpPost("webhook/stripe")]
    public async Task<IActionResult> ProcessStripeWebhook(
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Read raw request body for signature validation
            Request.EnableBuffering();
            using var reader = new StreamReader(Request.Body);
            var payload = await reader.ReadToEndAsync(cancellationToken);
            Request.Body.Position = 0;

            // Get signature header
            if (!Request.Headers.TryGetValue("Stripe-Signature", out var signatureHeader))
            {
                logger.LogWarning("Webhook received without Stripe-Signature header.");
                return Unauthorized(ApiResponse<object>.Unauthorized("Missing webhook signature."));
            }

            try
            {
                // Validate webhook and extract event
                var paymentProvider = paymentProviderFactory.GetProvider("stripe");
                var webhookEvent = await paymentProvider.ValidateWebhookAsync(
                    payload, signatureHeader.ToString(), cancellationToken);

                // Process based on event type
                switch (webhookEvent.EventType)
                {
                    case "charge.succeeded":
                    case "payment_intent.succeeded":
                        await donationTransactionService.ProcessSuccessAsync(
                            "stripe",
                            webhookEvent.PaymentData.TransactionId,
                            webhookEvent.PaymentData.AmountPaid,
                            webhookEvent.PaymentData.Currency,
                            cancellationToken);
                        logger.LogInformation("Webhook processed: Payment succeeded for transaction {TransactionId}.", webhookEvent.PaymentData.TransactionId);
                        break;

                    case "charge.failed":
                    case "payment_intent.payment_failed":
                        await donationTransactionService.ProcessFailureAsync(
                            "stripe",
                            webhookEvent.PaymentData.TransactionId,
                            failureReason: webhookEvent.PaymentData.FailureReason,
                            cancellationToken);
                        logger.LogInformation("Webhook processed: Payment failed for transaction {TransactionId}.", webhookEvent.PaymentData.TransactionId);
                        break;

                    case "charge.refunded":
                        // Find donation by provider transaction ID and process refund
                        var donation = await donationRepository.GetDonationByProviderTransactionIdAsync(
                            "stripe", webhookEvent.PaymentData.TransactionId, cancellationToken);
                        if (donation is not null)
                        {
                            await donationTransactionService.ProcessRefundAsync(donation.Id, cancellationToken);
                            logger.LogInformation("Webhook processed: Payment refunded for transaction {TransactionId}.", webhookEvent.PaymentData.TransactionId);
                        }
                        break;

                    default:
                        logger.LogInformation("Webhook event type not handled: {EventType}", webhookEvent.EventType);
                        break;
                }

                // Always return 200 OK to prevent Stripe retry storm
                // Idempotent processing ensures safety
                return Ok(new { received = true });
            }
            catch (PaymentProviderException ex)
            {
                logger.LogWarning(ex, "Webhook signature validation failed: {ErrorCode}", ex.ErrorCode);
                return Unauthorized(ApiResponse<object>.Unauthorized($"Webhook validation failed: {ex.Message}"));
            }
        }
        catch (System.Exception exception)
        {
            logger.LogError(exception, "Failed to process Stripe webhook.");
            // Return 200 to prevent retry storm, but log the error
            return Ok(new { received = true, error = exception.Message });
        }
    }
}
