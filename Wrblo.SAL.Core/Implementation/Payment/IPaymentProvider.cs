using Wrblo.SAL.Shared.Entities;

namespace Wrblo.SAL.Core.Implementation.Payment;

/// <summary>
/// Represents a payment provider (e.g., Stripe, PayPal) for handling payment sessions, verification, webhooks, and refunds.
/// </summary>
public interface IPaymentProvider
{
    /// <summary>
    /// Creates a payment session for checkout, returning a session ID and hosted checkout URL.
    /// </summary>
    /// <param name="campaignId">Campaign being funded</param>
    /// <param name="amountDonated">Amount in smallest currency unit (e.g., cents for USD)</param>
    /// <param name="currency">ISO 4217 currency code (e.g., "usd")</param>
    /// <param name="userEmail">User email for receipt/communication</param>
    /// <param name="idempotencyKey">Unique key to prevent duplicate charges on retry</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Session ID and hosted checkout URL</returns>
    Task<PaymentSessionResponse> CreatePaymentSessionAsync(
        long campaignId,
        long amountDonated,
        string currency,
        string userEmail,
        string idempotencyKey,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Verifies payment status by querying the provider (truth-of-record).
    /// Never trust client-supplied success claims; always verify server-side.
    /// </summary>
    /// <param name="sessionId">Session ID returned from CreatePaymentSessionAsync</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Payment status and transaction details</returns>
    Task<PaymentVerificationResponse> VerifyPaymentAsync(
        string sessionId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Validates and parses a webhook event using HMAC signature verification.
    /// </summary>
    /// <param name="payload">Raw webhook payload</param>
    /// <param name="signature">Webhook signature header (e.g., Stripe-Signature)</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Parsed webhook event with payment details</returns>
    Task<WebhookEventResponse> ValidateWebhookAsync(
        string payload,
        string signature,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Requests a refund for a completed payment.
    /// </summary>
    /// <param name="providerTransactionId">Original transaction ID from provider</param>
    /// <param name="amountRefund">Amount to refund (nullable for full refund)</param>
    /// <param name="idempotencyKey">Unique key to prevent duplicate refunds</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Refund ID and status</returns>
    Task<RefundResponse> RefundPaymentAsync(
        string providerTransactionId,
        long? amountRefund = null,
        string? idempotencyKey = null,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Response from creating a payment session.
/// </summary>
public sealed record PaymentSessionResponse
{
    public required string SessionId { get; init; }
    public required string CheckoutUrl { get; init; }
    public DateTime ExpiresAt { get; init; }
}

/// <summary>
/// Response from verifying a payment.
/// </summary>
public sealed record PaymentVerificationResponse
{
    public required string SessionId { get; init; }
    public required PaymentStatus Status { get; init; }
    public string? TransactionId { get; init; }
    public long? AmountPaid { get; init; }
    public string? Currency { get; init; }
    public DateTime? PaidAt { get; init; }
    public string? FailureReason { get; init; }
}

/// <summary>
/// Response from validating a webhook event.
/// </summary>
public sealed record WebhookEventResponse
{
    public required string EventId { get; init; }
    public required string EventType { get; init; }
    public required WebhookPaymentData PaymentData { get; init; }
    public DateTime OccurredAt { get; init; }
}

/// <summary>
/// Payment data embedded in webhook event.
/// </summary>
public sealed record WebhookPaymentData
{
    public required string SessionId { get; init; }
    public required string TransactionId { get; init; }
    public required PaymentStatus Status { get; init; }
    public long AmountPaid { get; init; }
    public string Currency { get; init; } = string.Empty;
    public string? FailureReason { get; init; }
}

/// <summary>
/// Response from requesting a refund.
/// </summary>
public sealed record RefundResponse
{
    public required string RefundId { get; init; }
    public required RefundStatus Status { get; init; }
    public long AmountRefunded { get; init; }
    public DateTime CreatedAt { get; init; }
}

/// <summary>
/// Refund status enum.
/// </summary>
public enum RefundStatus
{
    Pending = 0,
    Succeeded = 1,
    Failed = 2,
    Cancelled = 3
}
