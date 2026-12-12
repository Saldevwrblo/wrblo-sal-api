using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Wrblo.SAL.Shared.Entities;
using Wrblo.SAL.Shared.ViewModels;

namespace Wrblo.SAL.Core.Implementation.Payment;

public sealed class StripePaymentProvider : IPaymentProvider
{
    private readonly HttpClient _httpClient;
    private readonly string _secretKey;
    private readonly string _webhookSecret;
    private readonly ILogger<StripePaymentProvider> _logger;
    private const string StripeApiBaseUrl = "https://api.stripe.com/v1";

    public StripePaymentProvider(
        HttpClient httpClient,
        PaymentProviderOptions options,
        ILogger<StripePaymentProvider> logger)
    {
        _httpClient = httpClient;
        _secretKey = options.Stripe?.SecretKey
            ?? throw new InvalidOperationException("Stripe:SecretKey configuration is missing.");
        _webhookSecret = options.Stripe?.WebhookSecret
            ?? throw new InvalidOperationException("Stripe:WebhookSecret configuration is missing.");
        _logger = logger;
    }

    public async Task<PaymentSessionResponse> CreatePaymentSessionAsync(
        long campaignId,
        long amountDonated,
        string currency,
        string userEmail,
        string idempotencyKey,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Post, $"{StripeApiBaseUrl}/checkout/sessions")
            {
                Content = new FormUrlEncodedContent(new[]
                {
                    new KeyValuePair<string, string>("payment_method_types[]", "card"),
                    new KeyValuePair<string, string>("mode", "payment"),
                    new KeyValuePair<string, string>("success_url", $"https://yourapp.com/donation/success?session_id={{CHECKOUT_SESSION_ID}}"),
                    new KeyValuePair<string, string>("cancel_url", $"https://yourapp.com/donation/cancel"),
                    new KeyValuePair<string, string>("customer_email", userEmail),
                    new KeyValuePair<string, string>("metadata[campaign_id]", campaignId.ToString()),
                    new KeyValuePair<string, string>("line_items[0][price_data][currency]", currency),
                    new KeyValuePair<string, string>("line_items[0][price_data][unit_amount]", amountDonated.ToString()),
                    new KeyValuePair<string, string>("line_items[0][price_data][product_data][name]", $"Campaign {campaignId} Donation"),
                    new KeyValuePair<string, string>("line_items[0][quantity]", "1"),
                })
            };

            AddAuthorizationHeader(request);
            request.Headers.Add("Idempotency-Key", idempotencyKey);

            using var response = await _httpClient.SendAsync(request, cancellationToken);
            var content = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Stripe checkout session creation failed: {StatusCode} {Content}", response.StatusCode, content);
                throw ParseStripeError(content, response.StatusCode);
            }

            using var doc = JsonDocument.Parse(content);
            var root = doc.RootElement;

            var sessionId = root.GetProperty("id").GetString()
                ?? throw new InvalidOperationException("Stripe session ID not found in response.");
            var url = root.GetProperty("url").GetString()
                ?? throw new InvalidOperationException("Stripe checkout URL not found in response.");

            _logger.LogInformation("Stripe checkout session created: SessionId={SessionId}", sessionId);

            return new PaymentSessionResponse
            {
                SessionId = sessionId,
                CheckoutUrl = url,
                ExpiresAt = DateTime.UtcNow.AddHours(24)
            };
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (PaymentProviderException)
        {
            throw;
        }
        catch (System.Exception exception)
        {
            _logger.LogError(exception, "Failed to create Stripe checkout session.");
            throw new PaymentProviderException("Failed to create payment session.", exception);
        }
    }

    public async Task<PaymentVerificationResponse> VerifyPaymentAsync(
        string sessionId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new HttpRequestMessage(
                HttpMethod.Get,
                $"{StripeApiBaseUrl}/checkout/sessions/{Uri.EscapeDataString(sessionId)}");
            AddAuthorizationHeader(request);

            using var response = await _httpClient.SendAsync(request, cancellationToken);
            var content = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Stripe session verification failed: {StatusCode} {Content}", response.StatusCode, content);
                throw ParseStripeError(content, response.StatusCode);
            }

            using var doc = JsonDocument.Parse(content);
            var root = doc.RootElement;

            var paymentStatus = root.GetProperty("payment_status").GetString() switch
            {
                "paid" => PaymentStatus.Succeeded,
                "unpaid" => PaymentStatus.Pending,
                _ => PaymentStatus.Failed
            };

            var transactionId = paymentStatus == PaymentStatus.Succeeded
                ? root.GetProperty("payment_intent").GetString()
                : null;

            var amountTotal = root.TryGetProperty("amount_total", out var amountProp)
                ? (long?)amountProp.GetInt64()
                : null;

            var currency = root.TryGetProperty("currency", out var currencyProp)
                ? currencyProp.GetString()
                : null;

            _logger.LogInformation(
                "Stripe session verified: SessionId={SessionId}, Status={Status}, TransactionId={TransactionId}",
                sessionId, paymentStatus, transactionId);

            return new PaymentVerificationResponse
            {
                SessionId = sessionId,
                Status = paymentStatus,
                TransactionId = transactionId,
                AmountPaid = amountTotal,
                Currency = currency,
                PaidAt = paymentStatus == PaymentStatus.Succeeded ? DateTime.UtcNow : null
            };
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (PaymentProviderException)
        {
            throw;
        }
        catch (System.Exception exception)
        {
            _logger.LogError(exception, "Failed to verify Stripe payment for session {SessionId}.", sessionId);
            throw new PaymentProviderException("Failed to verify payment.", exception);
        }
    }

    public async Task<WebhookEventResponse> ValidateWebhookAsync(
        string payload,
        string signature,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Validate webhook signature using HMAC-SHA256
            ValidateWebhookSignature(payload, signature);

            using var doc = JsonDocument.Parse(payload);
            var root = doc.RootElement;

            var eventId = root.GetProperty("id").GetString()
                ?? throw new InvalidOperationException("Event ID not found in webhook payload.");
            var eventType = root.GetProperty("type").GetString()
                ?? throw new InvalidOperationException("Event type not found in webhook payload.");
            var createdProp = root.GetProperty("created").GetInt64();
            var createdAt = UnixTimeStampToDateTime(createdProp);

            var dataObj = root.GetProperty("data").GetProperty("object");
            var sessionId = dataObj.GetProperty("id").GetString()
                ?? throw new InvalidOperationException("Session ID not found in webhook event.");
            var paymentIntentId = dataObj.GetProperty("payment_intent").GetString()
                ?? throw new InvalidOperationException("Payment intent ID not found in webhook event.");
            var paymentStatus = dataObj.GetProperty("payment_status").GetString() switch
            {
                "paid" => PaymentStatus.Succeeded,
                "unpaid" => PaymentStatus.Pending,
                _ => PaymentStatus.Failed
            };
            var amountTotal = dataObj.GetProperty("amount_total").GetInt64();
            var currency = dataObj.GetProperty("currency").GetString() ?? "usd";

            _logger.LogInformation(
                "Webhook validated: EventId={EventId}, EventType={EventType}, SessionId={SessionId}",
                eventId, eventType, sessionId);

            return new WebhookEventResponse
            {
                EventId = eventId,
                EventType = eventType,
                OccurredAt = createdAt,
                PaymentData = new WebhookPaymentData
                {
                    SessionId = sessionId,
                    TransactionId = paymentIntentId,
                    Status = paymentStatus,
                    AmountPaid = amountTotal,
                    Currency = currency
                }
            };
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (PaymentProviderException)
        {
            throw;
        }
        catch (System.Exception exception)
        {
            _logger.LogError(exception, "Failed to validate webhook signature.");
            throw new PaymentProviderException("Invalid webhook signature or payload.", exception);
        }
    }

    public async Task<RefundResponse> RefundPaymentAsync(
        string providerTransactionId,
        long? amountRefund = null,
        string? idempotencyKey = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var parameters = new List<KeyValuePair<string, string>>
            {
                new KeyValuePair<string, string>("payment_intent", providerTransactionId)
            };

            if (amountRefund.HasValue)
            {
                parameters.Add(new KeyValuePair<string, string>("amount", amountRefund.Value.ToString()));
            }

            var request = new HttpRequestMessage(HttpMethod.Post, $"{StripeApiBaseUrl}/refunds")
            {
                Content = new FormUrlEncodedContent(parameters)
            };

            AddAuthorizationHeader(request);
            if (!string.IsNullOrEmpty(idempotencyKey))
            {
                request.Headers.Add("Idempotency-Key", idempotencyKey);
            }

            using var response = await _httpClient.SendAsync(request, cancellationToken);
            var content = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Stripe refund failed: {StatusCode} {Content}", response.StatusCode, content);
                throw ParseStripeError(content, response.StatusCode);
            }

            using var doc = JsonDocument.Parse(content);
            var root = doc.RootElement;

            var refundId = root.GetProperty("id").GetString()
                ?? throw new InvalidOperationException("Refund ID not found in response.");
            var refundStatus = root.GetProperty("status").GetString() switch
            {
                "succeeded" => RefundStatus.Succeeded,
                "pending" => RefundStatus.Pending,
                "failed" => RefundStatus.Failed,
                _ => RefundStatus.Cancelled
            };
            var amountRefunded = root.GetProperty("amount").GetInt64();

            _logger.LogInformation("Stripe refund created: RefundId={RefundId}, Status={Status}", refundId, refundStatus);

            return new RefundResponse
            {
                RefundId = refundId,
                Status = refundStatus,
                AmountRefunded = amountRefunded,
                CreatedAt = DateTime.UtcNow
            };
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (PaymentProviderException)
        {
            throw;
        }
        catch (System.Exception exception)
        {
            _logger.LogError(exception, "Failed to refund Stripe payment {TransactionId}.", providerTransactionId);
            throw new PaymentProviderException("Failed to process refund.", exception);
        }
    }

    private void AddAuthorizationHeader(HttpRequestMessage request)
    {
        var credentials = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{_secretKey}:"));
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", credentials);
    }

    private void ValidateWebhookSignature(string payload, string signature)
    {
        // Stripe Webhook-Signature format: t=1614556800,v1=signature...
        var parts = signature.Split(',');
        var timestamp = string.Empty;
        var providedSignature = string.Empty;

        foreach (var part in parts)
        {
            var keyValue = part.Split('=', 2);
            if (keyValue.Length != 2) continue;

            if (keyValue[0] == "t")
                timestamp = keyValue[1];
            else if (keyValue[0] == "v1")
                providedSignature = keyValue[1];
        }

        if (string.IsNullOrEmpty(timestamp) || string.IsNullOrEmpty(providedSignature))
        {
            throw PaymentProviderException.Create(
                "Invalid webhook signature format.",
                errorCode: "INVALID_SIGNATURE_FORMAT");
        }

        // Prevent replay attacks: check timestamp is recent (within 5 minutes)
        if (long.TryParse(timestamp, out var unixTime))
        {
            var webhookTime = UnixTimeStampToDateTime(unixTime);
            if (DateTime.UtcNow.Subtract(webhookTime).TotalSeconds > 300)
            {
                throw PaymentProviderException.Create(
                    "Webhook signature timestamp is too old.",
                    errorCode: "SIGNATURE_REPLAY_ATTACK");
            }
        }

        // Compute expected signature
        var signedContent = $"{timestamp}.{payload}";
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(_webhookSecret));
        var computedSignature = Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(signedContent))).ToLower();

        if (!computedSignature.Equals(providedSignature, StringComparison.OrdinalIgnoreCase))
        {
            throw PaymentProviderException.Create(
                "Webhook signature verification failed.",
                errorCode: "SIGNATURE_MISMATCH");
        }
    }

    private PaymentProviderException ParseStripeError(string responseContent, System.Net.HttpStatusCode statusCode)
    {
        try
        {
            using var doc = JsonDocument.Parse(responseContent);
            var root = doc.RootElement;

            if (root.TryGetProperty("error", out var errorObj))
            {
                var errorCode = errorObj.TryGetProperty("code", out var codeProp)
                    ? codeProp.GetString()
                    : null;
                var errorMessage = errorObj.TryGetProperty("message", out var msgProp)
                    ? msgProp.GetString()
                    : null;
                var errorType = errorObj.TryGetProperty("type", out var typeProp)
                    ? typeProp.GetString()
                    : null;

                return PaymentProviderException.Create(
                    errorType ?? "Payment provider error",
                    errorCode: errorCode,
                    errorMessage: errorMessage,
                    httpStatusCode: (int)statusCode);
            }
        }
        catch
        {
            // Fallback if JSON parsing fails
        }

        return PaymentProviderException.Create(
            $"Stripe API error: {statusCode}",
            httpStatusCode: (int)statusCode);
    }

    private static DateTime UnixTimeStampToDateTime(long unixTimeStamp)
    {
        var dateTime = new DateTime(1970, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc);
        dateTime = dateTime.AddSeconds(unixTimeStamp).ToUniversalTime();
        return dateTime;
    }
}
