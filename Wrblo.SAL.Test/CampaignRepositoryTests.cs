//using Microsoft.EntityFrameworkCore;
//using Xunit;
//using Wrblo.SAL.Core.Context;
//using Wrblo.SAL.Core.Implementation.Repositories;
//using Wrblo.SAL.Core.Implementation.Services;
//using Wrblo.SAL.Shared.Entities;

//namespace Wrblo.SAL.Test;

//public sealed class CampaignRepositoryTests : IDisposable
//{
//    private readonly AppDbContext _dbContext;
//    private readonly CampaignRepository _repository;

//    public CampaignRepositoryTests()
//    {
//        var options = new DbContextOptionsBuilder<AppDbContext>()
//            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
//            .Options;

//        _dbContext = new AppDbContext(options);
//        _repository = new CampaignRepository(_dbContext, new Logger<CampaignRepository>());
//    }

//    public void Dispose()
//    {
//        _dbContext?.Dispose();
//    }

//    private static ILogger<CampaignRepository> GetMockLogger()
//    {
//        return new Logger<CampaignRepository>();
//    }

//    #region CRUD Tests

//    [Fact]
//    public async Task AddAsync_CreatesCampaignInDatabase()
//    {
//        var campaign = new Campaign
//        {
//            Name = "Test Campaign",
//            Description = "Test Description",
//            TotalCost = 1000m,
//            Items = new List<CampaignItem>
//            {
//                new() { Description = "Item 1", Cost = 500m, DisplayOrder = 0 },
//                new() { Description = "Item 2", Cost = 500m, DisplayOrder = 1 }
//            }
//        };

//        await _repository.AddAsync(campaign, CancellationToken.None);

//        var saved = await _dbContext.Campaigns.FirstOrDefaultAsync();
//        Assert.NotNull(saved);
//        Assert.Equal("Test Campaign", saved.Name);
//        Assert.Equal(1000m, saved.TotalCost);
//    }

//    [Fact]
//    public async Task GetCampaignByIdAsync_ReturnsActiveCampaign()
//    {
//        var campaign = new Campaign
//        {
//            Name = "Active Campaign",
//            TotalCost = 500m,
//            Status = CampaignStatus.Active
//        };
//        _dbContext.Campaigns.Add(campaign);
//        await _dbContext.SaveChangesAsync();

//        var retrieved = await _repository.GetCampaignByIdAsync(campaign.Id, CancellationToken.None);

//        Assert.NotNull(retrieved);
//        Assert.Equal(campaign.Id, retrieved.Id);
//        Assert.Equal("Active Campaign", retrieved.Name);
//    }

//    [Fact]
//    public async Task GetCampaignByIdAsync_ExcludesSoftDeletedCampaigns()
//    {
//        var campaign = new Campaign
//        {
//            Name = "Deleted Campaign",
//            TotalCost = 500m,
//            IsDeleted = true
//        };
//        _dbContext.Campaigns.Add(campaign);
//        await _dbContext.SaveChangesAsync();

//        var retrieved = await _repository.GetCampaignByIdAsync(campaign.Id, CancellationToken.None);

//        Assert.Null(retrieved);
//    }

//    [Fact]
//    public async Task UpdateAsync_UpdatesCampaignFields()
//    {
//        var campaign = new Campaign { Name = "Original", TotalCost = 500m };
//        _dbContext.Campaigns.Add(campaign);
//        await _dbContext.SaveChangesAsync();

//        campaign.Name = "Updated";
//        await _repository.UpdateAsync(campaign, CancellationToken.None);

//        var updated = await _dbContext.Campaigns.FirstAsync();
//        Assert.Equal("Updated", updated.Name);
//    }

//    [Fact]
//    public async Task DeleteAsync_SoftDeletesCampaign()
//    {
//        var campaign = new Campaign { Name = "To Delete", TotalCost = 500m };
//        _dbContext.Campaigns.Add(campaign);
//        await _dbContext.SaveChangesAsync();

//        await _repository.DeleteAsync(campaign.Id, CancellationToken.None);

//        var deleted = await _dbContext.Campaigns.IgnoreQueryFilters().FirstAsync(c => c.Id == campaign.Id);
//        Assert.True(deleted.IsDeleted);
//    }

//    #endregion

//    #region Active Campaigns Tests

//    [Fact]
//    public async Task GetActiveCampaignsAsync_ReturnsOnlyActiveCampaigns()
//    {
//        _dbContext.Campaigns.AddRange(
//            new Campaign { Name = "Active 1", Status = CampaignStatus.Active, TotalCost = 100m },
//            new Campaign { Name = "Paused", Status = CampaignStatus.Paused, TotalCost = 100m },
//            new Campaign { Name = "Active 2", Status = CampaignStatus.Active, TotalCost = 100m },
//            new Campaign { Name = "Completed", Status = CampaignStatus.Completed, TotalCost = 100m }
//        );
//        await _dbContext.SaveChangesAsync();

//        var active = await _repository.GetActiveCampaignsAsync(1, 10, CancellationToken.None);

//        Assert.Equal(2, active.Count);
//        Assert.All(active, c => Assert.Equal(CampaignStatus.Active, c.Status));
//    }

//    [Fact]
//    public async Task GetActiveCampaignsAsync_ExcludesSoftDeleted()
//    {
//        _dbContext.Campaigns.AddRange(
//            new Campaign { Name = "Active", Status = CampaignStatus.Active, TotalCost = 100m },
//            new Campaign { Name = "Active Deleted", Status = CampaignStatus.Active, TotalCost = 100m, IsDeleted = true }
//        );
//        await _dbContext.SaveChangesAsync();

//        var active = await _repository.GetActiveCampaignsAsync(1, 10, CancellationToken.None);

//        Assert.Single(active);
//        Assert.Equal("Active", active.First().Name);
//    }

//    [Fact]
//    public async Task GetActiveCampaignsAsync_Pagination()
//    {
//        for (int i = 1; i <= 15; i++)
//        {
//            _dbContext.Campaigns.Add(new Campaign { Name = $"Campaign {i}", Status = CampaignStatus.Active, TotalCost = 100m });
//        }
//        await _dbContext.SaveChangesAsync();

//        var page1 = await _repository.GetActiveCampaignsAsync(1, 10, CancellationToken.None);
//        var page2 = await _repository.GetActiveCampaignsAsync(2, 10, CancellationToken.None);

//        Assert.Equal(10, page1.Count);
//        Assert.Equal(5, page2.Count);
//    }

//    [Fact]
//    public async Task GetActiveCampaignsCountAsync_ReturnsCorrectCount()
//    {
//        _dbContext.Campaigns.AddRange(
//            new Campaign { Name = "Active 1", Status = CampaignStatus.Active, TotalCost = 100m },
//            new Campaign { Name = "Active 2", Status = CampaignStatus.Active, TotalCost = 100m },
//            new Campaign { Name = "Paused", Status = CampaignStatus.Paused, TotalCost = 100m }
//        );
//        await _dbContext.SaveChangesAsync();

//        var count = await _repository.GetActiveCampaignsCountAsync(CancellationToken.None);

//        Assert.Equal(2, count);
//    }

//    #endregion

//    #region Campaign Items Tests

//    [Fact]
//    public async Task AddAsync_IncludesCampaignItems()
//    {
//        var campaign = new Campaign
//        {
//            Name = "Campaign with Items",
//            TotalCost = 150m,
//            Items = new List<CampaignItem>
//            {
//                new() { Description = "Item 1", Cost = 100m, DisplayOrder = 0 },
//                new() { Description = "Item 2", Cost = 50m, DisplayOrder = 1 }
//            }
//        };

//        await _repository.AddAsync(campaign, CancellationToken.None);

//        var saved = await _dbContext.Campaigns.Include(c => c.Items).FirstAsync();
//        Assert.Equal(2, saved.Items.Count);
//    }

//    [Fact]
//    public async Task GetCampaignByIdAsync_IncludesItems()
//    {
//        var campaign = new Campaign
//        {
//            Name = "Campaign",
//            TotalCost = 100m,
//            Items = new List<CampaignItem>
//            {
//                new() { Description = "Item 1", Cost = 100m, DisplayOrder = 0 }
//            }
//        };
//        _dbContext.Campaigns.Add(campaign);
//        await _dbContext.SaveChangesAsync();

//        var retrieved = await _repository.GetCampaignByIdAsync(campaign.Id, CancellationToken.None);

//        Assert.NotNull(retrieved);
//        Assert.Single(retrieved.Items);
//    }

//    [Fact]
//    public async Task GetActiveCampaignByIdAsync_ReturnsOnlyActiveCampaign()
//    {
//        var activeCampaign = new Campaign { Name = "Active", Status = CampaignStatus.Active, TotalCost = 100m };
//        var pausedCampaign = new Campaign { Name = "Paused", Status = CampaignStatus.Paused, TotalCost = 100m };
//        _dbContext.Campaigns.AddRange(activeCampaign, pausedCampaign);
//        await _dbContext.SaveChangesAsync();

//        var retrieved = await _repository.GetActiveCampaignByIdAsync(activeCampaign.Id, CancellationToken.None);
//        var notActive = await _repository.GetActiveCampaignByIdAsync(pausedCampaign.Id, CancellationToken.None);

//        Assert.NotNull(retrieved);
//        Assert.Null(notActive);
//    }

//    #endregion
//}
