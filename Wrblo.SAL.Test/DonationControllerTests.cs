//using Microsoft.AspNetCore.Http;
//using Microsoft.AspNetCore.Mvc;
//using Moq;
//using System.Security.Claims;
//using Xunit;
//using Wrblo_SAL.Controllers;
//using Wrblo.SAL.Core.Implementation.Payment;
//using Wrblo.SAL.Core.Implementation.Repositories;
//using Wrblo.SAL.Core.Implementation.Services;
//using Wrblo.SAL.Shared.DTO.Request;
//using Wrblo.SAL.Shared.DTO.Response;
//using Wrblo.SAL.Shared.Entities;
//using Wrblo.SAL.Shared.ViewModels;

//namespace Wrblo.SAL.Test;

//public sealed class DonationControllerTests
//{
//    private readonly Mock<IDonationTransactionService> _transactionServiceMock;
//    private readonly Mock<IDonationRepository> _repositoryMock;
//    private readonly Mock<IPaymentProviderFactory> _providerFactoryMock;
//    private readonly Mock<ILogger<DonationController>> _loggerMock;
//    private readonly DonationController _controller;

//    public DonationControllerTests()
//    {
//        _transactionServiceMock = new Mock<IDonationTransactionService>();
//        _repositoryMock = new Mock<IDonationRepository>();
//        _providerFactoryMock = new Mock<IPaymentProviderFactory>();
//        _loggerMock = new Mock<ILogger<DonationController>>();

//        _controller = new DonationController(
//            _transactionServiceMock.Object,
//            _repositoryMock.Object,
//            _providerFactoryMock.Object,
//            _loggerMock.Object);
//    }

//    private void SetupAuthorization(string userId, params string[] roles)
//    {
//        var claims = new List<Claim>
//        {
//            new(ClaimTypes.NameIdentifier, userId)
//        };
//        foreach (var role in roles)
//        {
//            claims.Add(new Claim(ClaimTypes.Role, role));
//        }

//        var identity = new ClaimsIdentity(claims, "TestAuthType");
//        var principal = new ClaimsPrincipal(identity);

//        _controller.ControllerContext = new ControllerContext
//        {
//            HttpContext = new DefaultHttpContext { User = principal }
//        };
//    }

//    private Campaign CreateTestCampaign(long id = 1)
//    {
//        return new Campaign
//        {
//            Id = id,
//            Name = "Test Campaign",
//            TotalCost = 1000m,
//            Status = CampaignStatus.Active,
//            Items = new List<CampaignItem> { new() { Cost = 1000m, DisplayOrder = 0 } }
//        };
//    }

//    private Donation CreateTestDonation(long id = 1, long campaignId = 1)
//    {
//        return new Donation
//        {
//            Id = id,
//            CampaignId = campaignId,
//            TotalDonated = 100m,
//            Currency = "USD",
//            PaymentProvider = "stripe",
//            Status = PaymentStatus.Pending,
//            Campaign = CreateTestCampaign(campaignId)
//        };
//    }

//    #region Initiate Donation Tests

//    [Fact]
//    public async Task InitiateDonation_AuthenticatedUserCanInitiate()
//    {
//        SetupAuthorization("user-123", "User");

//        var request = new DonationInitiationRequest
//        {
//            CampaignId = 1,
//            AmountDonated = 100m,
//            Currency = "USD"
//        };

//        var response = new DonationInitiationResponse
//        {
//            DonationId = 1,
//            PaymentProvider = "stripe",
//            CheckoutUrl = "https://checkout.stripe.com/pay/session123",
//            Status = PaymentStatus.Pending,
//            ExpiresAt = DateTime.UtcNow.AddHours(1)
//        };

//        _transactionServiceMock
//            .Setup(s => s.InitiateDonationAsync("user-123", request, It.IsAny<CancellationToken>()))
//            .ReturnsAsync(response);

//        var result = await _controller.InitiateDonation(request, CancellationToken.None);

//        var createdResult = Assert.IsType<CreatedAtActionResult>(result);
//        var apiResponse = Assert.IsType<ApiResponse<DonationInitiationResponse>>(createdResult.Value);
//        Assert.Equal(100m, apiResponse.Data.DonationId);
//    }

//    [Fact]
//    public async Task InitiateDonation_ReturnsCheckoutUrl()
//    {
//        SetupAuthorization("user-123", "User");

//        var request = new DonationInitiationRequest
//        {
//            CampaignId = 1,
//            AmountDonated = 100m,
//            Currency = "USD"
//        };

//        var response = new DonationInitiationResponse
//        {
//            DonationId = 1,
//            PaymentProvider = "stripe",
//            CheckoutUrl = "https://checkout.stripe.com/pay/session123",
//            Status = PaymentStatus.Pending,
//            ExpiresAt = DateTime.UtcNow.AddHours(1)
//        };

//        _transactionServiceMock
//            .Setup(s => s.InitiateDonationAsync(It.IsAny<string>(), request, It.IsAny<CancellationToken>()))
//            .ReturnsAsync(response);

//        var result = await _controller.InitiateDonation(request, CancellationToken.None);

//        var createdResult = Assert.IsType<CreatedAtActionResult>(result);
//        var apiResponse = Assert.IsType<ApiResponse<DonationInitiationResponse>>(createdResult.Value);
//        Assert.NotEmpty(apiResponse.Data.CheckoutUrl);
//    }

//    [Fact]
//    public async Task InitiateDonation_UnauthenticatedUserCannotInitiate()
//    {
//        // No authorization setup
//        _controller.ControllerContext = new ControllerContext
//        {
//            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal() }
//        };

//        var request = new DonationInitiationRequest
//        {
//            CampaignId = 1,
//            AmountDonated = 100m,
//            Currency = "USD"
//        };

//        var result = await _controller.InitiateDonation(request, CancellationToken.None);

//        // Should return Unauthorized or similar based on authorization middleware
//        // Controller itself may throw if User.FindFirstValue returns null
//    }

//    [Fact]
//    public async Task InitiateDonation_ReturnsBadRequestWhenCampaignNotActive()
//    {
//        SetupAuthorization("user-123", "User");

//        var request = new DonationInitiationRequest
//        {
//            CampaignId = 999,
//            AmountDonated = 100m,
//            Currency = "USD"
//        };

//        _transactionServiceMock
//            .Setup(s => s.InitiateDonationAsync("user-123", request, It.IsAny<CancellationToken>()))
//            .ThrowsAsync(new InvalidOperationException("Campaign is not active"));

//        var result = await _controller.InitiateDonation(request, CancellationToken.None);

//        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result);
//    }

//    #endregion

//    #region Donation History Tests

//    [Fact]
//    public async Task GetDonationHistory_ReturnsUserDonations()
//    {
//        SetupAuthorization("user-123", "User");

//        var donations = new List<Donation>
//        {
//            CreateTestDonation(1, 1),
//            CreateTestDonation(2, 2)
//        };

//        _repositoryMock
//            .Setup(r => r.GetDonationsByUserIdAsync("user-123", 1, 10, It.IsAny<CancellationToken>()))
//            .ReturnsAsync(donations);

//        _repositoryMock
//            .Setup(r => r.GetDonationCountByUserIdAsync("user-123", It.IsAny<CancellationToken>()))
//            .ReturnsAsync(2);

//        var result = await _controller.GetDonationHistory(1, 10, CancellationToken.None);

//        var okResult = Assert.IsType<OkObjectResult>(result);
//        var response = Assert.IsType<ApiResponse<DonationHistoryResponse>>(okResult.Value);
//        Assert.Equal(2, response.Data.Donations.Count);
//    }

//    [Fact]
//    public async Task GetDonationHistory_SupportsPagination()
//    {
//        SetupAuthorization("user-123", "User");

//        var donations = new List<Donation> { CreateTestDonation(1) };

//        _repositoryMock
//            .Setup(r => r.GetDonationsByUserIdAsync("user-123", 2, 5, It.IsAny<CancellationToken>()))
//            .ReturnsAsync(donations);

//        _repositoryMock
//            .Setup(r => r.GetDonationCountByUserIdAsync("user-123", It.IsAny<CancellationToken>()))
//            .ReturnsAsync(15);

//        var result = await _controller.GetDonationHistory(2, 5, CancellationToken.None);

//        var okResult = Assert.IsType<OkObjectResult>(result);
//        var response = Assert.IsType<ApiResponse<DonationHistoryResponse>>(okResult.Value);
//        Assert.Equal(2, response.Data.Page);
//        Assert.Equal(5, response.Data.PageSize);
//        Assert.Equal(15, response.Data.TotalCount);
//    }

//    [Fact]
//    public async Task GetDonationHistory_ReturnsEmptyWhenNoDonations()
//    {
//        SetupAuthorization("user-123", "User");

//        _repositoryMock
//            .Setup(r => r.GetDonationsByUserIdAsync("user-123", 1, 10, It.IsAny<CancellationToken>()))
//            .ReturnsAsync(new List<Donation>());

//        _repositoryMock
//            .Setup(r => r.GetDonationCountByUserIdAsync("user-123", It.IsAny<CancellationToken>()))
//            .ReturnsAsync(0);

//        var result = await _controller.GetDonationHistory(1, 10, CancellationToken.None);

//        var okResult = Assert.IsType<OkObjectResult>(result);
//        var response = Assert.IsType<ApiResponse<DonationHistoryResponse>>(okResult.Value);
//        Assert.Empty(response.Data.Donations);
//    }

//    #endregion

//    #region Get Single Donation Tests

//    [Fact]
//    public async Task GetDonation_UserCanViewOwnDonation()
//    {
//        SetupAuthorization("user-123", "User");

//        var donation = CreateTestDonation();
//        donation.UserDonations = new List<UserDonation>
//        {
//            new() { UserId = "user-123", DonationId = 1, AmountDonated = 100m }
//        };

//        _repositoryMock
//            .Setup(r => r.GetDonationByIdAsync(1, It.IsAny<CancellationToken>()))
//            .ReturnsAsync(donation);

//        var result = await _controller.GetDonation(1, CancellationToken.None);

//        var okResult = Assert.IsType<OkObjectResult>(result);
//        var response = Assert.IsType<ApiResponse<DonationResponse>>(okResult.Value);
//        Assert.Equal(100m, response.Data.AmountDonated);
//    }

//    [Fact]
//    public async Task GetDonation_UserCannotViewOtherUserDonation()
//    {
//        SetupAuthorization("user-123", "User");

//        var donation = CreateTestDonation();
//        donation.UserDonations = new List<UserDonation>
//        {
//            new() { UserId = "user-456", DonationId = 1, AmountDonated = 100m }
//        };

//        _repositoryMock
//            .Setup(r => r.GetDonationByIdAsync(1, It.IsAny<CancellationToken>()))
//            .ReturnsAsync(donation);

//        var result = await _controller.GetDonation(1, CancellationToken.None);

//        var forbidResult = Assert.IsType<ForbidResult>(result);
//    }

//    [Fact]
//    public async Task GetDonation_AdminCanViewAnyDonation()
//    {
//        SetupAuthorization("admin-user", "Admin");

//        var donation = CreateTestDonation();
//        donation.UserDonations = new List<UserDonation>
//        {
//            new() { UserId = "user-456", DonationId = 1, AmountDonated = 100m }
//        };

//        _repositoryMock
//            .Setup(r => r.GetDonationByIdAsync(1, It.IsAny<CancellationToken>()))
//            .ReturnsAsync(donation);

//        var result = await _controller.GetDonation(1, CancellationToken.None);

//        var okResult = Assert.IsType<OkObjectResult>(result);
//    }

//    [Fact]
//    public async Task GetDonation_Returns404WhenNotFound()
//    {
//        SetupAuthorization("user-123", "User");

//        _repositoryMock
//            .Setup(r => r.GetDonationByIdAsync(999, It.IsAny<CancellationToken>()))
//            .ReturnsAsync((Donation)null);

//        var result = await _controller.GetDonation(999, CancellationToken.None);

//        var notFoundResult = Assert.IsType<NotFoundObjectResult>(result);
//    }

//    #endregion

//    #region Webhook Handler Tests

//    [Fact]
//    public async Task ProcessStripeWebhook_SuccessfulValidation()
//    {
//        // Setup webhook event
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

//        var mockProvider = new Mock<IPaymentProvider>();
//        mockProvider
//            .Setup(p => p.ValidateWebhookAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
//            .ReturnsAsync(webhookEvent);

//        _providerFactoryMock
//            .Setup(f => f.GetProvider("stripe"))
//            .Returns(mockProvider.Object);

//        _transactionServiceMock
//            .Setup(s => s.ProcessSuccessAsync("stripe", "txn_123", 100m, "USD", It.IsAny<CancellationToken>()))
//            .Returns(Task.CompletedTask);

//        var httpContext = new DefaultHttpContext();
//        httpContext.Request.Body = new MemoryStream();
//        await httpContext.Request.Body.WriteAsync(System.Text.Encoding.UTF8.GetBytes("{\"id\": \"evt_123\"}"));
//        httpContext.Request.Body.Position = 0;
//        httpContext.Request.Headers["Stripe-Signature"] = "valid_signature";

//        _controller.ControllerContext = new ControllerContext { HttpContext = httpContext };

//        var result = await _controller.ProcessStripeWebhook(CancellationToken.None);

//        var okResult = Assert.IsType<OkObjectResult>(result);
//    }

//    [Fact]
//    public async Task ProcessStripeWebhook_MissingSignatureReturns401()
//    {
//        var httpContext = new DefaultHttpContext();
//        httpContext.Request.Body = new MemoryStream();
//        httpContext.Request.Headers.Remove("Stripe-Signature");

//        _controller.ControllerContext = new ControllerContext { HttpContext = httpContext };

//        var result = await _controller.ProcessStripeWebhook(CancellationToken.None);

//        var unauthorizedResult = Assert.IsType<UnauthorizedObjectResult>(result);
//    }

//    [Fact]
//    public async Task ProcessStripeWebhook_InvalidSignatureThrowsException()
//    {
//        var mockProvider = new Mock<IPaymentProvider>();
//        mockProvider
//            .Setup(p => p.ValidateWebhookAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
//            .ThrowsAsync(new PaymentProviderException("Invalid signature", "INVALID_SIGNATURE"));

//        _providerFactoryMock
//            .Setup(f => f.GetProvider("stripe"))
//            .Returns(mockProvider.Object);

//        var httpContext = new DefaultHttpContext();
//        httpContext.Request.Body = new MemoryStream();
//        await httpContext.Request.Body.WriteAsync(System.Text.Encoding.UTF8.GetBytes("{\"id\": \"evt_123\"}"));
//        httpContext.Request.Body.Position = 0;
//        httpContext.Request.Headers["Stripe-Signature"] = "invalid_signature";

//        _controller.ControllerContext = new ControllerContext { HttpContext = httpContext };

//        var result = await _controller.ProcessStripeWebhook(CancellationToken.None);

//        var unauthorizedResult = Assert.IsType<UnauthorizedObjectResult>(result);
//    }

//    [Fact]
//    public async Task ProcessStripeWebhook_HandlesChargeSucceededEvent()
//    {
//        var webhookEvent = new WebhookEventResponse
//        {
//            EventType = "charge.succeeded",
//            PaymentData = new PaymentData
//            {
//                TransactionId = "txn_success",
//                AmountPaid = 50m,
//                Currency = "EUR"
//            }
//        };

//        var mockProvider = new Mock<IPaymentProvider>();
//        mockProvider
//            .Setup(p => p.ValidateWebhookAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
//            .ReturnsAsync(webhookEvent);

//        _providerFactoryMock
//            .Setup(f => f.GetProvider("stripe"))
//            .Returns(mockProvider.Object);

//        _transactionServiceMock
//            .Setup(s => s.ProcessSuccessAsync("stripe", "txn_success", 50m, "EUR", It.IsAny<CancellationToken>()))
//            .Returns(Task.CompletedTask);

//        var httpContext = new DefaultHttpContext();
//        httpContext.Request.Body = new MemoryStream();
//        await httpContext.Request.Body.WriteAsync(System.Text.Encoding.UTF8.GetBytes("{\"id\": \"evt_123\"}"));
//        httpContext.Request.Body.Position = 0;
//        httpContext.Request.Headers["Stripe-Signature"] = "valid_signature";

//        _controller.ControllerContext = new ControllerContext { HttpContext = httpContext };

//        var result = await _controller.ProcessStripeWebhook(CancellationToken.None);

//        _transactionServiceMock.Verify(s => s.ProcessSuccessAsync(
//            "stripe", "txn_success", 50m, "EUR", It.IsAny<CancellationToken>()), Times.Once);
//    }

//    [Fact]
//    public async Task ProcessStripeWebhook_HandlesChargeFailedEvent()
//    {
//        var webhookEvent = new WebhookEventResponse
//        {
//            EventType = "charge.failed",
//            PaymentData = new PaymentData
//            {
//                TransactionId = "txn_failed",
//                AmountPaid = 100m,
//                Currency = "USD",
//                FailureReason = "Card declined"
//            }
//        };

//        var mockProvider = new Mock<IPaymentProvider>();
//        mockProvider
//            .Setup(p => p.ValidateWebhookAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
//            .ReturnsAsync(webhookEvent);

//        _providerFactoryMock
//            .Setup(f => f.GetProvider("stripe"))
//            .Returns(mockProvider.Object);

//        _transactionServiceMock
//            .Setup(s => s.ProcessFailureAsync("stripe", "txn_failed", "Card declined", It.IsAny<CancellationToken>()))
//            .Returns(Task.CompletedTask);

//        var httpContext = new DefaultHttpContext();
//        httpContext.Request.Body = new MemoryStream();
//        await httpContext.Request.Body.WriteAsync(System.Text.Encoding.UTF8.GetBytes("{\"id\": \"evt_123\"}"));
//        httpContext.Request.Body.Position = 0;
//        httpContext.Request.Headers["Stripe-Signature"] = "valid_signature";

//        _controller.ControllerContext = new ControllerContext { HttpContext = httpContext };

//        var result = await _controller.ProcessStripeWebhook(CancellationToken.None);

//        _transactionServiceMock.Verify(s => s.ProcessFailureAsync(
//            "stripe", "txn_failed", "Card declined", It.IsAny<CancellationToken>()), Times.Once);
//    }

//    #endregion
//}
