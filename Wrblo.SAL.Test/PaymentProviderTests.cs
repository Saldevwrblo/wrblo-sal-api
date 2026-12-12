//using Microsoft.Extensions.Logging;
//using Microsoft.Extensions.Options;
//using Moq;
//using Xunit;
//using Wrblo.SAL.Core.Implementation.Payment;
//using Wrblo.SAL.Shared.Entities;
//using Wrblo.SAL.Shared.ViewModels;

//namespace Wrblo.SAL.Test;

//public sealed class PaymentProviderTests
//{
//    #region PaymentProviderFactory Tests

//    [Fact]
//    public void PaymentProviderFactory_GetProvider_ReturnsStripeProvider()
//    {
//        var mockServiceProvider = new Mock<IServiceProvider>();
//        var mockProvider = new Mock<IPaymentProvider>();
//        var mockOptions = new Mock<IOptions<PaymentProviderOptions>>();
//        var mockLogger = new Mock<ILogger<PaymentProviderFactory>>();

//        mockServiceProvider
//            .Setup(sp => sp.GetService(typeof(StripePaymentProvider)))
//            .Returns(mockProvider.Object);

//        var factory = new PaymentProviderFactory(mockServiceProvider.Object, mockOptions.Object, mockLogger.Object);
//        var provider = factory.GetProvider("stripe");

//        Assert.NotNull(provider);
//    }

//    [Fact]
//    public void PaymentProviderFactory_GetProvider_CaseInsensitive()
//    {
//        var mockServiceProvider = new Mock<IServiceProvider>();
//        var mockProvider = new Mock<IPaymentProvider>();
//        var mockOptions = new Mock<IOptions<PaymentProviderOptions>>();
//        var mockLogger = new Mock<ILogger<PaymentProviderFactory>>();

//        mockServiceProvider
//            .Setup(sp => sp.GetService(It.IsAny<Type>()))
//            .Returns(mockProvider.Object);

//        var factory = new PaymentProviderFactory(mockServiceProvider.Object, mockOptions.Object, mockLogger.Object);

//        var provider1 = factory.GetProvider("stripe");
//        var provider2 = factory.GetProvider("STRIPE");
//        var provider3 = factory.GetProvider("Stripe");

//        Assert.NotNull(provider1);
//        Assert.NotNull(provider2);
//        Assert.NotNull(provider3);
//    }

//    [Fact]
//    public void PaymentProviderFactory_GetProvider_ThrowsForUnsupportedProvider()
//    {
//        var mockServiceProvider = new Mock<IServiceProvider>();
//        mockServiceProvider
//            .Setup(sp => sp.GetService(It.IsAny<Type>()))
//            .Returns(null);

//        var factory = new PaymentProviderFactory(mockServiceProvider.Object);

//        Assert.Throws<NotSupportedException>(() => factory.GetProvider("unknown"));
//    }

//    #endregion

//    #region Mock Payment Provider Tests

//    [Fact]
//    public async Task IPaymentProvider_CreatePaymentSessionAsync_ReturnsSessionWithCheckoutUrl()
//    {
//        var mockProvider = new Mock<IPaymentProvider>();
//        var expectedResponse = new CreatePaymentSessionResponse
//        {
//            CheckoutUrl = "https://checkout.stripe.com/pay/session123",
//            SessionId = "session123",
//            ExpiresAt = DateTime.UtcNow.AddHours(1)
//        };

//        mockProvider
//            .Setup(p => p.CreatePaymentSessionAsync(
//                It.IsAny<decimal>(),
//                It.IsAny<string>(),
//                It.IsAny<string>(),
//                It.IsAny<CancellationToken>()))
//            .ReturnsAsync(expectedResponse);

//        var response = await mockProvider.Object.CreatePaymentSessionAsync(
//            100m, "USD", "stripe", CancellationToken.None);

//        Assert.NotNull(response);
//        Assert.NotEmpty(response.CheckoutUrl);
//        Assert.NotEmpty(response.SessionId);
//    }

//    [Fact]
//    public async Task IPaymentProvider_VerifyPaymentAsync_ValidatesPaymentSuccess()
//    {
//        var mockProvider = new Mock<IPaymentProvider>();
//        var expectedResponse = new VerifyPaymentResponse
//        {
//            IsValid = true,
//            TransactionId = "txn_123",
//            Amount = 100m,
//            Currency = "USD",
//            Status = "succeeded"
//        };

//        mockProvider
//            .Setup(p => p.VerifyPaymentAsync(
//                It.IsAny<string>(),
//                It.IsAny<CancellationToken>()))
//            .ReturnsAsync(expectedResponse);

//        var response = await mockProvider.Object.VerifyPaymentAsync("session123", CancellationToken.None);

//        Assert.NotNull(response);
//        Assert.True(response.IsValid);
//        Assert.Equal(100m, response.Amount);
//        Assert.Equal("succeeded", response.Status);
//    }

//    [Fact]
//    public async Task IPaymentProvider_ValidateWebhookAsync_ValidatesSignature()
//    {
//        var mockProvider = new Mock<IPaymentProvider>();
//        var webhookEvent = new WebhookEventResponse
//        {
//            EventType = "charge.succeeded",
//            PaymentData = new PaymentData
//            {
//                TransactionId = "txn_123",
//                AmountPaid = 100m,
//                Currency = "USD"
//            }
//        };

//        mockProvider
//            .Setup(p => p.ValidateWebhookAsync(
//                It.IsAny<string>(),
//                It.IsAny<string>(),
//                It.IsAny<CancellationToken>()))
//            .ReturnsAsync(webhookEvent);

//        var response = await mockProvider.Object.ValidateWebhookAsync(
//            "payload", "signature", CancellationToken.None);

//        Assert.NotNull(response);
//        Assert.Equal("charge.succeeded", response.EventType);
//        Assert.Equal("txn_123", response.PaymentData.TransactionId);
//    }

//    [Fact]
//    public async Task IPaymentProvider_ValidateWebhookAsync_ThrowsOnInvalidSignature()
//    {
//        var mockProvider = new Mock<IPaymentProvider>();

//        mockProvider
//            .Setup(p => p.ValidateWebhookAsync(
//                It.IsAny<string>(),
//                It.IsAny<string>(),
//                It.IsAny<CancellationToken>()))
//            .ThrowsAsync(new PaymentProviderException("Invalid signature", "INVALID_SIGNATURE"));

//        var ex = await Assert.ThrowsAsync<PaymentProviderException>(
//            () => mockProvider.Object.ValidateWebhookAsync("payload", "bad_signature", CancellationToken.None));

//        Assert.Equal("INVALID_SIGNATURE", ex.ErrorCode);
//    }

//    [Fact]
//    public async Task IPaymentProvider_RefundPaymentAsync_ReturnsRefundStatus()
//    {
//        var mockProvider = new Mock<IPaymentProvider>();
//        var expectedResponse = new RefundResponse
//        {
//            RefundId = "ref_123",
//            Status = RefundStatus.Succeeded,
//            Amount = 100m,
//            Timestamp = DateTime.UtcNow
//        };

//        mockProvider
//            .Setup(p => p.RefundPaymentAsync(
//                It.IsAny<string>(),
//                It.IsAny<string>(),
//                It.IsAny<decimal>(),
//                It.IsAny<CancellationToken>()))
//            .ReturnsAsync(expectedResponse);

//        var response = await mockProvider.Object.RefundPaymentAsync(
//            "txn_123", "stripe", 100m, CancellationToken.None);

//        Assert.NotNull(response);
//        Assert.Equal(RefundStatus.Succeeded, response.Status);
//        Assert.Equal(100m, response.Amount);
//    }

//    #endregion

//    #region Webhook Event Types Tests

//    [Theory]
//    [InlineData("charge.succeeded")]
//    [InlineData("payment_intent.succeeded")]
//    [InlineData("charge.failed")]
//    [InlineData("payment_intent.payment_failed")]
//    [InlineData("charge.refunded")]
//    public void WebhookEventResponse_SupportedEventTypes(string eventType)
//    {
//        var webhookEvent = new WebhookEventResponse
//        {
//            EventType = eventType,
//            PaymentData = new PaymentData
//            {
//                TransactionId = "txn_123",
//                AmountPaid = 100m,
//                Currency = "USD"
//            }
//        };

//        Assert.NotNull(webhookEvent);
//        Assert.Equal(eventType, webhookEvent.EventType);
//    }

//    #endregion

//    #region Payment Provider Exception Tests

//    [Fact]
//    public void PaymentProviderException_StoresErrorCode()
//    {
//        var ex = new PaymentProviderException("Test error", "TEST_ERROR");

//        Assert.Equal("TEST_ERROR", ex.ErrorCode);
//        Assert.Equal("Test error", ex.Message);
//    }

//    [Fact]
//    public void PaymentProviderException_WithInnerException()
//    {
//        var inner = new Exception("Inner error");
//        var ex = new PaymentProviderException("Test error", "TEST_ERROR", inner);

//        Assert.Equal("TEST_ERROR", ex.ErrorCode);
//        Assert.Equal(inner, ex.InnerException);
//    }

//    #endregion

//    #region Payment Verification Response Tests

//    [Fact]
//    public void VerifyPaymentResponse_ValidPayment()
//    {
//        var response = new VerifyPaymentResponse
//        {
//            IsValid = true,
//            TransactionId = "txn_123",
//            Amount = 100m,
//            Currency = "USD",
//            Status = "succeeded"
//        };

//        Assert.True(response.IsValid);
//        Assert.Equal("txn_123", response.TransactionId);
//        Assert.Equal(100m, response.Amount);
//    }

//    [Fact]
//    public void VerifyPaymentResponse_InvalidPayment()
//    {
//        var response = new VerifyPaymentResponse
//        {
//            IsValid = false,
//            TransactionId = null,
//            Amount = 0m,
//            Status = "failed"
//        };

//        Assert.False(response.IsValid);
//        Assert.Null(response.TransactionId);
//    }

//    #endregion

//    #region Refund Status Tests

//    [Theory]
//    [InlineData(RefundStatus.Succeeded)]
//    [InlineData(RefundStatus.Failed)]
//    [InlineData(RefundStatus.Pending)]
//    public void RefundResponse_VariousStatuses(RefundStatus status)
//    {
//        var response = new RefundResponse
//        {
//            RefundId = "ref_123",
//            Status = status,
//            Amount = 100m,
//            Timestamp = DateTime.UtcNow
//        };

//        Assert.Equal(status, response.Status);
//        Assert.Equal(100m, response.Amount);
//    }

//    #endregion
//}
