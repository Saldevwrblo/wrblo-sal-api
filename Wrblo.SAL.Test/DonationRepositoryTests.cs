//using Microsoft.EntityFrameworkCore;
//using Xunit;
//using Wrblo.SAL.Core.Context;
//using Wrblo.SAL.Core.Implementation.Repositories;
//using Wrblo.SAL.Core.Implementation.Services;
//using Wrblo.SAL.Shared.Entities;

//namespace Wrblo.SAL.Test;

//public sealed class DonationRepositoryTests : IDisposable
//{
//    private readonly AppDbContext _dbContext;
//    private readonly DonationRepository _repository;

//    public DonationRepositoryTests()
//    {
//        var options = new DbContextOptionsBuilder<AppDbContext>()
//            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
//            .Options;

//        _dbContext = new AppDbContext(options);
//        _repository = new DonationRepository(_dbContext, new Logger<DonationRepository>());
//    }

//    public void Dispose()
//    {
//        _dbContext?.Dispose();
//    }

//    private Campaign CreateTestCampaign(string name = "Test Campaign")
//    {
//        var campaign = new Campaign { Name = name, TotalCost = 1000m, Status = CampaignStatus.Active };
//        _dbContext.Campaigns.Add(campaign);
//        return campaign;
//    }

//    #region CRUD Tests

//    [Fact]
//    public async Task AddAsync_CreatesDonationInDatabase()
//    {
//        var campaign = CreateTestCampaign();
//        await _dbContext.SaveChangesAsync();

//        var donation = new Donation
//        {
//            CampaignId = campaign.Id,
//            TotalDonated = 100m,
//            Currency = "USD",
//            PaymentProvider = "stripe",
//            Status = PaymentStatus.Pending
//        };

//        await _repository.AddAsync(donation, CancellationToken.None);

//        var saved = await _dbContext.Donations.FirstOrDefaultAsync();
//        Assert.NotNull(saved);
//        Assert.Equal(100m, saved.TotalDonated);
//        Assert.Equal("USD", saved.Currency);
//    }

//    [Fact]
//    public async Task GetDonationByIdAsync_ReturnsDonation()
//    {
//        var campaign = CreateTestCampaign();
//        var donation = new Donation
//        {
//            CampaignId = campaign.Id,
//            TotalDonated = 50m,
//            Currency = "EUR",
//            PaymentProvider = "stripe"
//        };
//        _dbContext.Donations.Add(donation);
//        await _dbContext.SaveChangesAsync();

//        var retrieved = await _repository.GetDonationByIdAsync(donation.Id, CancellationToken.None);

//        Assert.NotNull(retrieved);
//        Assert.Equal(donation.Id, retrieved.Id);
//        Assert.Equal(50m, retrieved.TotalDonated);
//    }

//    [Fact]
//    public async Task GetDonationByIdAsync_IncludesUserDonations()
//    {
//        var campaign = CreateTestCampaign();
//        var donation = new Donation
//        {
//            CampaignId = campaign.Id,
//            TotalDonated = 100m,
//            Currency = "USD",
//            PaymentProvider = "stripe"
//        };
//        _dbContext.Donations.Add(donation);
//        await _dbContext.SaveChangesAsync();

//        var userDonation = new UserDonation
//        {
//            DonationId = donation.Id,
//            UserId = "user-123",
//            AmountDonated = 100m
//        };
//        _dbContext.UserDonations.Add(userDonation);
//        await _dbContext.SaveChangesAsync();

//        var retrieved = await _repository.GetDonationByIdAsync(donation.Id, CancellationToken.None);

//        Assert.NotNull(retrieved);
//        Assert.Single(retrieved.UserDonations);
//        Assert.Equal("user-123", retrieved.UserDonations.First().UserId);
//    }

//    [Fact]
//    public async Task UpdateAsync_UpdatesDonationFields()
//    {
//        var campaign = CreateTestCampaign();
//        var donation = new Donation
//        {
//            CampaignId = campaign.Id,
//            TotalDonated = 100m,
//            Currency = "USD",
//            PaymentProvider = "stripe",
//            Status = PaymentStatus.Pending
//        };
//        _dbContext.Donations.Add(donation);
//        await _dbContext.SaveChangesAsync();

//        donation.ProviderTransactionId = "txn_123";
//        donation.TransitionTo(PaymentStatus.Succeeded);
//        await _repository.UpdateAsync(donation, CancellationToken.None);

//        var updated = await _dbContext.Donations.FirstAsync();
//        Assert.Equal("txn_123", updated.ProviderTransactionId);
//        Assert.Equal(PaymentStatus.Succeeded, updated.Status);
//    }

//    #endregion

//    #region Provider Transaction ID Tests

//    [Fact]
//    public async Task GetDonationByProviderTransactionIdAsync_ReturnsDonation()
//    {
//        var campaign = CreateTestCampaign();
//        var donation = new Donation
//        {
//            CampaignId = campaign.Id,
//            TotalDonated = 100m,
//            Currency = "USD",
//            PaymentProvider = "stripe",
//            ProviderTransactionId = "txn_12345"
//        };
//        _dbContext.Donations.Add(donation);
//        await _dbContext.SaveChangesAsync();

//        var retrieved = await _repository.GetDonationByProviderTransactionIdAsync("stripe", "txn_12345", CancellationToken.None);

//        Assert.NotNull(retrieved);
//        Assert.Equal("txn_12345", retrieved.ProviderTransactionId);
//    }

//    [Fact]
//    public async Task GetDonationByProviderTransactionIdAsync_ReturnsNullWhenNotFound()
//    {
//        var retrieved = await _repository.GetDonationByProviderTransactionIdAsync("stripe", "nonexistent", CancellationToken.None);
//        Assert.Null(retrieved);
//    }

//    [Fact]
//    public async Task GetDonationByProviderTransactionIdAsync_MatchesProviderName()
//    {
//        var campaign = CreateTestCampaign();
//        var donation = new Donation
//        {
//            CampaignId = campaign.Id,
//            TotalDonated = 100m,
//            Currency = "USD",
//            PaymentProvider = "stripe",
//            ProviderTransactionId = "txn_123"
//        };
//        _dbContext.Donations.Add(donation);
//        await _dbContext.SaveChangesAsync();

//        var stripeResult = await _repository.GetDonationByProviderTransactionIdAsync("stripe", "txn_123", CancellationToken.None);
//        var paypalResult = await _repository.GetDonationByProviderTransactionIdAsync("paypal", "txn_123", CancellationToken.None);

//        Assert.NotNull(stripeResult);
//        Assert.Null(paypalResult);
//    }

//    #endregion

//    #region User Donation Tests

//    [Fact]
//    public async Task GetDonationsByUserIdAsync_ReturnsUserDonations()
//    {
//        var campaign = CreateTestCampaign();
//        var donation1 = new Donation { CampaignId = campaign.Id, TotalDonated = 100m, Currency = "USD", PaymentProvider = "stripe" };
//        var donation2 = new Donation { CampaignId = campaign.Id, TotalDonated = 50m, Currency = "USD", PaymentProvider = "stripe" };
//        _dbContext.Donations.AddRange(donation1, donation2);
//        await _dbContext.SaveChangesAsync();

//        var userDonation1 = new UserDonation { DonationId = donation1.Id, UserId = "user-123", AmountDonated = 100m };
//        var userDonation2 = new UserDonation { DonationId = donation2.Id, UserId = "user-123", AmountDonated = 50m };
//        _dbContext.UserDonations.AddRange(userDonation1, userDonation2);
//        await _dbContext.SaveChangesAsync();

//        var donations = await _repository.GetDonationsByUserIdAsync("user-123", 1, 10, CancellationToken.None);

//        Assert.Equal(2, donations.Count);
//        Assert.All(donations, d => Assert.Contains(d.UserDonations, ud => ud.UserId == "user-123"));
//    }

//    [Fact]
//    public async Task GetDonationsByUserIdAsync_Pagination()
//    {
//        var campaign = CreateTestCampaign();
//        for (int i = 1; i <= 15; i++)
//        {
//            var donation = new Donation { CampaignId = campaign.Id, TotalDonated = 100m, Currency = "USD", PaymentProvider = "stripe" };
//            _dbContext.Donations.Add(donation);
//        }
//        await _dbContext.SaveChangesAsync();

//        var donationIds = _dbContext.Donations.Select(d => d.Id).ToList();
//        for (int i = 0; i < 15; i++)
//        {
//            var userDonation = new UserDonation { DonationId = donationIds[i], UserId = "user-123", AmountDonated = 100m };
//            _dbContext.UserDonations.Add(userDonation);
//        }
//        await _dbContext.SaveChangesAsync();

//        var page1 = await _repository.GetDonationsByUserIdAsync("user-123", 1, 10, CancellationToken.None);
//        var page2 = await _repository.GetDonationsByUserIdAsync("user-123", 2, 10, CancellationToken.None);

//        Assert.Equal(10, page1.Count);
//        Assert.Equal(5, page2.Count);
//    }

//    [Fact]
//    public async Task GetDonationsByUserIdAsync_ReturnsEmptyWhenUserHasNoDonations()
//    {
//        var donations = await _repository.GetDonationsByUserIdAsync("unknown-user", 1, 10, CancellationToken.None);
//        Assert.Empty(donations);
//    }

//    [Fact]
//    public async Task GetDonationCountByUserIdAsync_ReturnsCorrectCount()
//    {
//        var campaign = CreateTestCampaign();
//        var donation1 = new Donation { CampaignId = campaign.Id, TotalDonated = 100m, Currency = "USD", PaymentProvider = "stripe" };
//        var donation2 = new Donation { CampaignId = campaign.Id, TotalDonated = 50m, Currency = "USD", PaymentProvider = "stripe" };
//        _dbContext.Donations.AddRange(donation1, donation2);
//        await _dbContext.SaveChangesAsync();

//        var userDonation1 = new UserDonation { DonationId = donation1.Id, UserId = "user-123", AmountDonated = 100m };
//        var userDonation2 = new UserDonation { DonationId = donation2.Id, UserId = "user-123", AmountDonated = 50m };
//        _dbContext.UserDonations.AddRange(userDonation1, userDonation2);
//        await _dbContext.SaveChangesAsync();

//        var count = await _repository.GetDonationCountByUserIdAsync("user-123", CancellationToken.None);

//        Assert.Equal(2, count);
//    }

//    #endregion

//    #region User Donation Association Tests

//    [Fact]
//    public async Task AddUserDonationAsync_CreatesAssociation()
//    {
//        var campaign = CreateTestCampaign();
//        var donation = new Donation { CampaignId = campaign.Id, TotalDonated = 100m, Currency = "USD", PaymentProvider = "stripe" };
//        _dbContext.Donations.Add(donation);
//        await _dbContext.SaveChangesAsync();

//        var userDonation = new UserDonation { DonationId = donation.Id, UserId = "user-123", AmountDonated = 100m };
//        await _repository.AddUserDonationAsync(userDonation, CancellationToken.None);

//        var retrieved = await _dbContext.UserDonations.FirstOrDefaultAsync();
//        Assert.NotNull(retrieved);
//        Assert.Equal("user-123", retrieved.UserId);
//    }

//    [Fact]
//    public async Task GetUserDonationByDonationIdAsync_ReturnsAssociation()
//    {
//        var campaign = CreateTestCampaign();
//        var donation = new Donation { CampaignId = campaign.Id, TotalDonated = 100m, Currency = "USD", PaymentProvider = "stripe" };
//        _dbContext.Donations.Add(donation);
//        await _dbContext.SaveChangesAsync();

//        var userDonation = new UserDonation { DonationId = donation.Id, UserId = "user-123", AmountDonated = 100m };
//        _dbContext.UserDonations.Add(userDonation);
//        await _dbContext.SaveChangesAsync();

//        var retrieved = await _repository.GetUserDonationByDonationIdAsync(donation.Id, CancellationToken.None);

//        Assert.NotNull(retrieved);
//        Assert.Equal(donation.Id, retrieved.DonationId);
//        Assert.Equal("user-123", retrieved.UserId);
//    }

//    #endregion
//}
