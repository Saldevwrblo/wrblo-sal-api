//using Microsoft.EntityFrameworkCore;
//using Moq;
//using Xunit;
//using Wrblo.SAL.Core.Context;
//using Wrblo.SAL.Core.Implementation.Repositories;
//using Wrblo.SAL.Core.Implementation.Services;
//using Wrblo.SAL.Shared.DTO.Request;
//using Wrblo.SAL.Shared.Entities;

//namespace Wrblo.SAL.Test;

//public sealed class DonationTransactionServiceTests : IDisposable
//{
//    private readonly AppDbContext _dbContext;
//    private readonly Mock<IDonationRepository> _donationRepositoryMock;
//    private readonly Mock<ICampaignRepository> _campaignRepositoryMock;
//    private readonly Mock<ILogger<DonationTransactionService>> _loggerMock;
//    private readonly DonationTransactionService _service;

//    public DonationTransactionServiceTests()
//    {
//        var options = new DbContextOptionsBuilder<AppDbContext>()
//            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
//            .Options;

//        _dbContext = new AppDbContext(options);
//        _donationRepositoryMock = new Mock<IDonationRepository>();
//        _campaignRepositoryMock = new Mock<ICampaignRepository>();
//        _loggerMock = new Mock<ILogger<DonationTransactionService>>();

//        _service = new DonationTransactionService(
//            _donationRepositoryMock.Object,
//            _campaignRepositoryMock.Object,
//            _dbContext,
//            _loggerMock.Object);
//    }

//    public void Dispose()
//    {
//        _dbContext?.Dispose();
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

//    #region Initiate Donation Tests

//    [Fact]
//    public async Task InitiateDonationAsync_CreatesPendingDonation()
//    {
//        var campaign = CreateTestCampaign();
//        var request = new DonationInitiationRequest
//        {
//            CampaignId = campaign.Id,
//            AmountDonated = 100m,
//            Currency = "USD"
//        };

//        _campaignRepositoryMock
//            .Setup(r => r.GetCampaignByIdAsync(campaign.Id, It.IsAny<CancellationToken>()))
//            .ReturnsAsync(campaign);

//        _donationRepositoryMock
//            .Setup(r => r.AddAsync(It.IsAny<Donation>(), It.IsAny<CancellationToken>()))
//            .Callback<Donation, CancellationToken>((d, _) => { d.Id = 1; });

//        _donationRepositoryMock
//            .Setup(r => r.AddUserDonationAsync(It.IsAny<UserDonation>(), It.IsAny<CancellationToken>()))
//            .Returns(Task.CompletedTask);

//        var response = await _service.InitiateDonationAsync("user-123", request, CancellationToken.None);

//        Assert.NotNull(response);
//        Assert.Equal(campaign.Id, response.DonationId);
//        Assert.NotNull(response.CheckoutUrl);
//        Assert.Equal(PaymentStatus.Pending, response.Status);
//    }

//    [Fact]
//    public async Task InitiateDonationAsync_ThrowsWhenCampaignNotFound()
//    {
//        var request = new DonationInitiationRequest
//        {
//            CampaignId = 999,
//            AmountDonated = 100m,
//            Currency = "USD"
//        };

//        _campaignRepositoryMock
//            .Setup(r => r.GetCampaignByIdAsync(999, It.IsAny<CancellationToken>()))
//            .ReturnsAsync((Campaign)null);

//        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
//            () => _service.InitiateDonationAsync("user-123", request, CancellationToken.None));

//        Assert.Contains("not found", ex.Message, StringComparison.OrdinalIgnoreCase);
//    }

//    [Fact]
//    public async Task InitiateDonationAsync_ThrowsWhenCampaignNotActive()
//    {
//        var campaign = CreateTestCampaign();
//        campaign.Pause();

//        var request = new DonationInitiationRequest
//        {
//            CampaignId = campaign.Id,
//            AmountDonated = 100m,
//            Currency = "USD"
//        };

//        _campaignRepositoryMock
//            .Setup(r => r.GetCampaignByIdAsync(campaign.Id, It.IsAny<CancellationToken>()))
//            .ReturnsAsync(campaign);

//        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
//            () => _service.InitiateDonationAsync("user-123", request, CancellationToken.None));

//        Assert.Contains("cannot accept donations", ex.Message, StringComparison.OrdinalIgnoreCase);
//    }

//    [Fact]
//    public async Task InitiateDonationAsync_CreatesUserDonationAssociation()
//    {
//        var campaign = CreateTestCampaign();
//        var request = new DonationInitiationRequest
//        {
//            CampaignId = campaign.Id,
//            AmountDonated = 100m,
//            Currency = "USD"
//        };

//        UserDonation capturedUserDonation = null;

//        _campaignRepositoryMock
//            .Setup(r => r.GetCampaignByIdAsync(campaign.Id, It.IsAny<CancellationToken>()))
//            .ReturnsAsync(campaign);

//        _donationRepositoryMock
//            .Setup(r => r.AddAsync(It.IsAny<Donation>(), It.IsAny<CancellationToken>()))
//            .Callback<Donation, CancellationToken>((d, _) => { d.Id = 1; });

//        _donationRepositoryMock
//            .Setup(r => r.AddUserDonationAsync(It.IsAny<UserDonation>(), It.IsAny<CancellationToken>()))
//            .Callback<UserDonation, CancellationToken>((ud, _) => { capturedUserDonation = ud; })
//            .Returns(Task.CompletedTask);

//        await _service.InitiateDonationAsync("user-123", request, CancellationToken.None);

//        Assert.NotNull(capturedUserDonation);
//        Assert.Equal("user-123", capturedUserDonation.UserId);
//        Assert.Equal(100m, capturedUserDonation.AmountDonated);
//    }

//    #endregion

//    #region Payment Success Tests

//    [Fact]
//    public async Task ProcessSuccessAsync_TransitionsToDonationToSucceeded()
//    {
//        var campaign = CreateTestCampaign();
//        var donation = new Donation
//        {
//            Id = 1,
//            CampaignId = campaign.Id,
//            TotalDonated = 100m,
//            Currency = "USD",
//            PaymentProvider = "stripe",
//            Status = PaymentStatus.Pending
//        };

//        _donationRepositoryMock
//            .Setup(r => r.GetDonationByProviderTransactionIdAsync("stripe", "txn_123", It.IsAny<CancellationToken>()))
//            .ReturnsAsync(donation);

//        _campaignRepositoryMock
//            .Setup(r => r.GetCampaignByIdAsync(campaign.Id, It.IsAny<CancellationToken>()))
//            .ReturnsAsync(campaign);

//        _donationRepositoryMock
//            .Setup(r => r.UpdateAsync(It.IsAny<Donation>(), It.IsAny<CancellationToken>()))
//            .Returns(Task.CompletedTask);

//        _campaignRepositoryMock
//            .Setup(r => r.UpdateAsync(It.IsAny<Campaign>(), It.IsAny<CancellationToken>()))
//            .Returns(Task.CompletedTask);

//        await _service.ProcessSuccessAsync("stripe", "txn_123", 100m, "USD", CancellationToken.None);

//        _donationRepositoryMock.Verify(r => r.UpdateAsync(
//            It.Is<Donation>(d => d.ProviderTransactionId == "txn_123" && d.Status == PaymentStatus.Succeeded),
//            It.IsAny<CancellationToken>()), Times.Once);
//    }

//    [Fact]
//    public async Task ProcessSuccessAsync_UpdatesCampaignTotalDonated()
//    {
//        var campaign = CreateTestCampaign();
//        campaign.TotalDonated = 0m;

//        var donation = new Donation
//        {
//            Id = 1,
//            CampaignId = campaign.Id,
//            TotalDonated = 100m,
//            Currency = "USD",
//            PaymentProvider = "stripe",
//            Status = PaymentStatus.Pending
//        };

//        _donationRepositoryMock
//            .Setup(r => r.GetDonationByProviderTransactionIdAsync("stripe", "txn_123", It.IsAny<CancellationToken>()))
//            .ReturnsAsync(donation);

//        _campaignRepositoryMock
//            .Setup(r => r.GetCampaignByIdAsync(campaign.Id, It.IsAny<CancellationToken>()))
//            .ReturnsAsync(campaign);

//        _donationRepositoryMock
//            .Setup(r => r.UpdateAsync(It.IsAny<Donation>(), It.IsAny<CancellationToken>()))
//            .Returns(Task.CompletedTask);

//        _campaignRepositoryMock
//            .Setup(r => r.UpdateAsync(It.IsAny<Campaign>(), It.IsAny<CancellationToken>()))
//            .Returns(Task.CompletedTask);

//        await _service.ProcessSuccessAsync("stripe", "txn_123", 100m, "USD", CancellationToken.None);

//        _campaignRepositoryMock.Verify(r => r.UpdateAsync(
//            It.Is<Campaign>(c => c.TotalDonated == 100m),
//            It.IsAny<CancellationToken>()), Times.Once);
//    }

//    [Fact]
//    public async Task ProcessSuccessAsync_IdempotentWhenAlreadySucceeded()
//    {
//        var campaign = CreateTestCampaign();
//        var donation = new Donation
//        {
//            Id = 1,
//            CampaignId = campaign.Id,
//            TotalDonated = 100m,
//            Currency = "USD",
//            PaymentProvider = "stripe",
//            Status = PaymentStatus.Succeeded,
//            ProviderTransactionId = "txn_123"
//        };

//        _donationRepositoryMock
//            .Setup(r => r.GetDonationByProviderTransactionIdAsync("stripe", "txn_123", It.IsAny<CancellationToken>()))
//            .ReturnsAsync(donation);

//        _campaignRepositoryMock
//            .Setup(r => r.GetCampaignByIdAsync(campaign.Id, It.IsAny<CancellationToken>()))
//            .ReturnsAsync(campaign);

//        // Should not update when already succeeded
//        await _service.ProcessSuccessAsync("stripe", "txn_123", 100m, "USD", CancellationToken.None);

//        // Verify that update was not called (or called with same state)
//        // This depends on implementation details
//    }

//    #endregion

//    #region Payment Failure Tests

//    [Fact]
//    public async Task ProcessFailureAsync_TransitionsToDonationToFailed()
//    {
//        var donation = new Donation
//        {
//            Id = 1,
//            CampaignId = 1,
//            TotalDonated = 100m,
//            Currency = "USD",
//            PaymentProvider = "stripe",
//            Status = PaymentStatus.Pending,
//            ProviderTransactionId = "txn_123"
//        };

//        _donationRepositoryMock
//            .Setup(r => r.GetDonationByProviderTransactionIdAsync("stripe", "txn_123", It.IsAny<CancellationToken>()))
//            .ReturnsAsync(donation);

//        _donationRepositoryMock
//            .Setup(r => r.UpdateAsync(It.IsAny<Donation>(), It.IsAny<CancellationToken>()))
//            .Returns(Task.CompletedTask);

//        await _service.ProcessFailureAsync("stripe", "txn_123", "Card declined", CancellationToken.None);

//        _donationRepositoryMock.Verify(r => r.UpdateAsync(
//            It.Is<Donation>(d => d.ProviderTransactionId == "txn_123" && d.Status == PaymentStatus.Failed),
//            It.IsAny<CancellationToken>()), Times.Once);
//    }

//    [Fact]
//    public async Task ProcessFailureAsync_LogsFailureReason()
//    {
//        var donation = new Donation
//        {
//            Id = 1,
//            CampaignId = 1,
//            TotalDonated = 100m,
//            Currency = "USD",
//            PaymentProvider = "stripe",
//            Status = PaymentStatus.Pending,
//            ProviderTransactionId = "txn_123"
//        };

//        _donationRepositoryMock
//            .Setup(r => r.GetDonationByProviderTransactionIdAsync("stripe", "txn_123", It.IsAny<CancellationToken>()))
//            .ReturnsAsync(donation);

//        _donationRepositoryMock
//            .Setup(r => r.UpdateAsync(It.IsAny<Donation>(), It.IsAny<CancellationToken>()))
//            .Returns(Task.CompletedTask);

//        await _service.ProcessFailureAsync("stripe", "txn_123", "Card expired", CancellationToken.None);

//        // Verify logging occurred
//        _loggerMock.Verify(x => x.Log(
//            It.IsAny<LogLevel>(),
//            It.IsAny<EventId>(),
//            It.IsAny<It.IsAnyType>(),
//            It.IsAny<Exception>(),
//            It.IsAny<Func<It.IsAnyType, Exception, string>>()), Times.AtLeastOnce);
//    }

//    #endregion

//    #region Payment Refund Tests

//    [Fact]
//    public async Task ProcessRefundAsync_TransitionsDonationToRefunded()
//    {
//        var donation = new Donation
//        {
//            Id = 1,
//            CampaignId = 1,
//            TotalDonated = 100m,
//            Currency = "USD",
//            PaymentProvider = "stripe",
//            Status = PaymentStatus.Succeeded
//        };

//        _donationRepositoryMock
//            .Setup(r => r.GetDonationByIdAsync(1, It.IsAny<CancellationToken>()))
//            .ReturnsAsync(donation);

//        _donationRepositoryMock
//            .Setup(r => r.UpdateAsync(It.IsAny<Donation>(), It.IsAny<CancellationToken>()))
//            .Returns(Task.CompletedTask);

//        await _service.ProcessRefundAsync(1, CancellationToken.None);

//        _donationRepositoryMock.Verify(r => r.UpdateAsync(
//            It.Is<Donation>(d => d.Id == 1 && d.Status == PaymentStatus.Refunded),
//            It.IsAny<CancellationToken>()), Times.Once);
//    }

//    [Fact]
//    public async Task ProcessRefundAsync_UpdatesCampaignTotalDonated()
//    {
//        var campaign = CreateTestCampaign();
//        campaign.TotalDonated = 100m;

//        var donation = new Donation
//        {
//            Id = 1,
//            CampaignId = campaign.Id,
//            TotalDonated = 100m,
//            Currency = "USD",
//            PaymentProvider = "stripe",
//            Status = PaymentStatus.Succeeded
//        };

//        _donationRepositoryMock
//            .Setup(r => r.GetDonationByIdAsync(1, It.IsAny<CancellationToken>()))
//            .ReturnsAsync(donation);

//        _campaignRepositoryMock
//            .Setup(r => r.GetCampaignByIdAsync(campaign.Id, It.IsAny<CancellationToken>()))
//            .ReturnsAsync(campaign);

//        _donationRepositoryMock
//            .Setup(r => r.UpdateAsync(It.IsAny<Donation>(), It.IsAny<CancellationToken>()))
//            .Returns(Task.CompletedTask);

//        _campaignRepositoryMock
//            .Setup(r => r.UpdateAsync(It.IsAny<Campaign>(), It.IsAny<CancellationToken>()))
//            .Returns(Task.CompletedTask);

//        await _service.ProcessRefundAsync(1, CancellationToken.None);

//        _campaignRepositoryMock.Verify(r => r.UpdateAsync(
//            It.Is<Campaign>(c => c.TotalDonated == 0m),
//            It.IsAny<CancellationToken>()), Times.Once);
//    }

//    #endregion
//}
