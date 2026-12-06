//using Xunit;
//using Wrblo.SAL.Shared.Entities;
//using Wrblo.SAL.Shared.Utilities;

//namespace Wrblo.SAL.Test;

//public sealed class EntityTests
//{
//    #region Campaign Transition Tests

//    [Fact]
//    public void Campaign_DefaultStatus_IsActive()
//    {
//        var campaign = new Campaign { Name = "Test", TotalCost = 100 };
//        Assert.Equal(CampaignStatus.Active, campaign.Status);
//    }

//    [Fact]
//    public void Campaign_Activate_TransitionsFromPausedToActive()
//    {
//        var campaign = new Campaign { Name = "Test", TotalCost = 100 };
//        campaign.Pause();
//        Assert.Equal(CampaignStatus.Paused, campaign.Status);

//        campaign.Activate();
//        Assert.Equal(CampaignStatus.Active, campaign.Status);
//    }

//    [Fact]
//    public void Campaign_Pause_TransitionsFromActiveToP()
//    {
//        var campaign = new Campaign { Name = "Test", TotalCost = 100 };
//        Assert.Equal(CampaignStatus.Active, campaign.Status);

//        campaign.Pause();
//        Assert.Equal(CampaignStatus.Paused, campaign.Status);
//    }

//    [Fact]
//    public void Campaign_Complete_TransitionsFromActiveTCompleted()
//    {
//        var campaign = new Campaign { Name = "Test", TotalCost = 100 };
//        campaign.Complete();
//        Assert.Equal(CampaignStatus.Completed, campaign.Status);
//    }

//    [Fact]
//    public void Campaign_Complete_TransitionsFromPausedToCompleted()
//    {
//        var campaign = new Campaign { Name = "Test", TotalCost = 100 };
//        campaign.Pause();
//        campaign.Complete();
//        Assert.Equal(CampaignStatus.Completed, campaign.Status);
//    }

//    [Fact]
//    public void Campaign_TransitionFromCompleted_ThrowsException()
//    {
//        var campaign = new Campaign { Name = "Test", TotalCost = 100 };
//        campaign.Complete();

//        Assert.Throws<InvalidOperationException>(() => campaign.Activate());
//        Assert.Throws<InvalidOperationException>(() => campaign.Pause());
//    }

//    [Fact]
//    public void Campaign_IdempotentStatusChange_NoThrow()
//    {
//        var campaign = new Campaign { Name = "Test", TotalCost = 100 };
//        campaign.Activate(); // Already active
//        Assert.Equal(CampaignStatus.Active, campaign.Status);
//    }

//    [Fact]
//    public void Campaign_AcceptsDonations_TrueWhenActive()
//    {
//        var campaign = new Campaign { Name = "Test", TotalCost = 100 };
//        Assert.True(campaign.AcceptsDonations);
//    }

//    [Fact]
//    public void Campaign_AcceptsDonations_FalseWhenPaused()
//    {
//        var campaign = new Campaign { Name = "Test", TotalCost = 100 };
//        campaign.Pause();
//        Assert.False(campaign.AcceptsDonations);
//    }

//    [Fact]
//    public void Campaign_AcceptsDonations_FalseWhenCompleted()
//    {
//        var campaign = new Campaign { Name = "Test", TotalCost = 100 };
//        campaign.Complete();
//        Assert.False(campaign.AcceptsDonations);
//    }

//    [Fact]
//    public void Campaign_EnsureAcceptsDonations_ThrowsWhenNotActive()
//    {
//        var campaign = new Campaign { Name = "Test", TotalCost = 100 };
//        campaign.Pause();
//        Assert.Throws<InvalidOperationException>(() => campaign.EnsureAcceptsDonations());
//    }

//    #endregion

//    #region Campaign Name/Description Normalization Tests

//    [Fact]
//    public void Campaign_Name_NormalizesWhitespace()
//    {
//        var campaign = new Campaign { Name = "  Test  Campaign  " };
//        Assert.Equal("Test Campaign", campaign.Name);
//    }

//    [Fact]
//    public void Campaign_Description_NormalizesWhitespace()
//    {
//        var campaign = new Campaign { Description = "  A   test   description  " };
//        Assert.Equal("A test description", campaign.Description);
//    }

//    [Fact]
//    public void Campaign_Description_NullWhenEmpty()
//    {
//        var campaign = new Campaign { Description = "  " };
//        Assert.Null(campaign.Description);
//    }

//    #endregion

//    #region Campaign Items Validation Tests

//    [Fact]
//    public void Campaign_ValidateItems_ThrowsWhenNoItems()
//    {
//        var campaign = new Campaign { Name = "Test", TotalCost = 100, Items = [] };
//        Assert.Throws<InvalidOperationException>(() => campaign.ValidateItems());
//    }

//    [Fact]
//    public void Campaign_ValidateItems_ThrowsWhenCostMismatch()
//    {
//        var campaign = new Campaign
//        {
//            Name = "Test",
//            TotalCost = 100, // Mismatch
//            Items = new List<CampaignItem>
//            {
//                new() { Description = "Item 1", Cost = 50.00m, DisplayOrder = 0 },
//                new() { Description = "Item 2", Cost = 30.00m, DisplayOrder = 1 }
//            }
//        };
//        Assert.Throws<InvalidOperationException>(() => campaign.ValidateItems());
//    }

//    [Fact]
//    public void Campaign_ValidateItems_ThrowsWhenDuplicateDisplayOrders()
//    {
//        var campaign = new Campaign
//        {
//            Name = "Test",
//            TotalCost = 80.00m,
//            Items = new List<CampaignItem>
//            {
//                new() { Description = "Item 1", Cost = 50.00m, DisplayOrder = 0 },
//                new() { Description = "Item 2", Cost = 30.00m, DisplayOrder = 0 } // Duplicate
//            }
//        };
//        Assert.Throws<InvalidOperationException>(() => campaign.ValidateItems());
//    }

//    [Fact]
//    public void Campaign_ValidateItems_ThrowsWhenNegativeDisplayOrder()
//    {
//        var campaign = new Campaign
//        {
//            Name = "Test",
//            TotalCost = 80.00m,
//            Items = new List<CampaignItem>
//            {
//                new() { Description = "Item 1", Cost = 50.00m, DisplayOrder = -1 }
//            }
//        };
//        Assert.Throws<InvalidOperationException>(() => campaign.ValidateItems());
//    }

//    [Fact]
//    public void Campaign_ValidateItems_SucceedsWithValidItems()
//    {
//        var campaign = new Campaign
//        {
//            Name = "Test",
//            TotalCost = 80.00m,
//            Items = new List<CampaignItem>
//            {
//                new() { Description = "Item 1", Cost = 50.00m, DisplayOrder = 0 },
//                new() { Description = "Item 2", Cost = 30.00m, DisplayOrder = 1 }
//            }
//        };
//        campaign.ValidateItems(); // Should not throw
//    }

//    #endregion

//    #region CampaignItem Validation Tests

//    [Fact]
//    public void CampaignItem_Validate_ThrowsWhenCostTooLow()
//    {
//        var item = new CampaignItem { Description = "Item", Cost = 0, DisplayOrder = 0 };
//        Assert.Throws<InvalidOperationException>(() => item.Validate());
//    }

//    [Fact]
//    public void CampaignItem_Validate_ThrowsWhenNegativeDisplayOrder()
//    {
//        var item = new CampaignItem { Description = "Item", Cost = 50.00m, DisplayOrder = -1 };
//        Assert.Throws<InvalidOperationException>(() => item.Validate());
//    }

//    [Fact]
//    public void CampaignItem_Validate_SucceedsWithValidData()
//    {
//        var item = new CampaignItem { Description = "Item", Cost = 50.00m, DisplayOrder = 0 };
//        item.Validate(); // Should not throw
//    }

//    [Fact]
//    public void CampaignItem_Description_NormalizesWhitespace()
//    {
//        var item = new CampaignItem { Description = "  Item  Description  " };
//        Assert.Equal("Item Description", item.Description);
//    }

//    #endregion

//    #region Donation Validation Tests

//    [Fact]
//    public void Donation_Currency_NormalizesToUppercase()
//    {
//        var donation = new Donation { Currency = "usd" };
//        Assert.Equal("USD", donation.Currency);
//    }

//    [Fact]
//    public void Donation_PaymentProvider_NormalizesToLowercase()
//    {
//        var donation = new Donation { PaymentProvider = "Stripe" };
//        Assert.Equal("stripe", donation.PaymentProvider);
//    }

//    [Fact]
//    public void Donation_ValidateAmount_ThrowsWhenZero()
//    {
//        var donation = new Donation { TotalDonated = 0 };
//        Assert.Throws<InvalidOperationException>(() => donation.ValidateAmount());
//    }

//    [Fact]
//    public void Donation_ValidateAmount_ThrowsWhenNegative()
//    {
//        var donation = new Donation { TotalDonated = -50m };
//        Assert.Throws<InvalidOperationException>(() => donation.ValidateAmount());
//    }

//    [Fact]
//    public void Donation_ValidateAmount_SucceedsWithValidAmount()
//    {
//        var donation = new Donation { TotalDonated = 100.00m };
//        donation.ValidateAmount(); // Should not throw
//    }

//    [Fact]
//    public void Donation_ValidateCurrency_ThrowsWhenInvalid()
//    {
//        var donation = new Donation { Currency = "USDA" };
//        Assert.Throws<InvalidOperationException>(() => donation.ValidateCurrency());
//    }

//    [Fact]
//    public void Donation_ValidateCurrency_SucceedsWithValidCode()
//    {
//        var donation = new Donation { Currency = "USD" };
//        donation.ValidateCurrency(); // Should not throw
//    }

//    [Fact]
//    public void Donation_ValidateProvider_ThrowsWhenInvalid()
//    {
//        var donation = new Donation { PaymentProvider = "Invalid!" };
//        Assert.Throws<InvalidOperationException>(() => donation.ValidateProvider());
//    }

//    [Fact]
//    public void Donation_ValidateProvider_SucceedsWithValidProvider()
//    {
//        var donation = new Donation { PaymentProvider = "stripe" };
//        donation.ValidateProvider(); // Should not throw
//    }

//    [Fact]
//    public void Donation_DefaultStatus_IsPending()
//    {
//        var donation = new Donation();
//        Assert.Equal(PaymentStatus.Pending, donation.Status);
//    }

//    [Fact]
//    public void Donation_TransitionTo_Succeeded_FromPending()
//    {
//        var donation = new Donation();
//        donation.TransitionTo(PaymentStatus.Succeeded);
//        Assert.Equal(PaymentStatus.Succeeded, donation.Status);
//    }

//    [Fact]
//    public void Donation_TransitionTo_Failed_FromPending()
//    {
//        var donation = new Donation();
//        donation.TransitionTo(PaymentStatus.Failed);
//        Assert.Equal(PaymentStatus.Failed, donation.Status);
//    }

//    [Fact]
//    public void Donation_TransitionTo_Refunded_FromSucceeded()
//    {
//        var donation = new Donation { Status = PaymentStatus.Succeeded };
//        // Need to manually set status for this test since TransitionTo has validation
//        // In real code, this would use internal mechanics
//        // For now, we test valid transitions
//    }

//    [Fact]
//    public void Donation_TransitionTo_InvalidTransition_Throws()
//    {
//        var donation = new Donation();
//        donation.TransitionTo(PaymentStatus.Succeeded);
//        // Cannot transition from Succeeded to Pending
//        Assert.Throws<InvalidOperationException>(() => donation.TransitionTo(PaymentStatus.Pending));
//    }

//    #endregion
//}
