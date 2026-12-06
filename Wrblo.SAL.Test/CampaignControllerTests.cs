//using Microsoft.AspNetCore.Http;
//using Microsoft.AspNetCore.Mvc;
//using Moq;
//using System.Security.Claims;
//using Xunit;
//using Wrblo_SAL.Controllers;
//using Wrblo.SAL.Core.Implementation.Repositories;
//using Wrblo.SAL.Shared.DTO.Request;
//using Wrblo.SAL.Shared.DTO.Response;
//using Wrblo.SAL.Shared.Entities;
//using Wrblo.SAL.Shared.ViewModels;

//namespace Wrblo.SAL.Test;

//public sealed class CampaignControllerTests
//{
//    private readonly Mock<ICampaignRepository> _repositoryMock;
//    private readonly Mock<ILogger<CampaignController>> _loggerMock;
//    private readonly CampaignController _controller;

//    public CampaignControllerTests()
//    {
//        _repositoryMock = new Mock<ICampaignRepository>();
//        _loggerMock = new Mock<ILogger<CampaignController>>();
//        _controller = new CampaignController(_repositoryMock.Object, _loggerMock.Object);
//    }

//    private Campaign CreateTestCampaign(long id = 1, CampaignStatus status = CampaignStatus.Active)
//    {
//        return new Campaign
//        {
//            Id = id,
//            Name = "Test Campaign",
//            Description = "Test Description",
//            TotalCost = 1000m,
//            TotalDonated = 100m,
//            Status = status,
//            Items = new List<CampaignItem>
//            {
//                new() { Id = 1, Description = "Item 1", Cost = 500m, DisplayOrder = 0 },
//                new() { Id = 2, Description = "Item 2", Cost = 500m, DisplayOrder = 1 }
//            }
//        };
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

//    #region Public List Campaigns Tests

//    [Fact]
//    public async Task ListActiveCampaigns_ReturnsActiveCampaigns()
//    {
//        var campaigns = new List<Campaign>
//        {
//            CreateTestCampaign(1, CampaignStatus.Active),
//            CreateTestCampaign(2, CampaignStatus.Active)
//        };

//        _repositoryMock
//            .Setup(r => r.GetActiveCampaignsAsync(1, 10, It.IsAny<CancellationToken>()))
//            .ReturnsAsync(campaigns);

//        _repositoryMock
//            .Setup(r => r.GetActiveCampaignsCountAsync(It.IsAny<CancellationToken>()))
//            .ReturnsAsync(2);

//        var result = await _controller.ListActiveCampaigns(1, 10, CancellationToken.None);

//        var okResult = Assert.IsType<OkObjectResult>(result);
//        var response = Assert.IsType<ApiResponse<CampaignListResponse>>(okResult.Value);
//        Assert.Equal(2, response.Data.Campaigns.Count);
//    }

//    [Fact]
//    public async Task ListActiveCampaigns_ExcludesInactiveCampaigns()
//    {
//        _repositoryMock
//            .Setup(r => r.GetActiveCampaignsAsync(1, 10, It.IsAny<CancellationToken>()))
//            .ReturnsAsync(new List<Campaign>());

//        _repositoryMock
//            .Setup(r => r.GetActiveCampaignsCountAsync(It.IsAny<CancellationToken>()))
//            .ReturnsAsync(0);

//        var result = await _controller.ListActiveCampaigns(1, 10, CancellationToken.None);

//        var okResult = Assert.IsType<OkObjectResult>(result);
//        var response = Assert.IsType<ApiResponse<CampaignListResponse>>(okResult.Value);
//        Assert.Empty(response.Data.Campaigns);
//    }

//    [Fact]
//    public async Task ListActiveCampaigns_SupportsPagination()
//    {
//        var campaigns = new List<Campaign> { CreateTestCampaign(1) };

//        _repositoryMock
//            .Setup(r => r.GetActiveCampaignsAsync(2, 5, It.IsAny<CancellationToken>()))
//            .ReturnsAsync(campaigns);

//        _repositoryMock
//            .Setup(r => r.GetActiveCampaignsCountAsync(It.IsAny<CancellationToken>()))
//            .ReturnsAsync(15);

//        var result = await _controller.ListActiveCampaigns(2, 5, CancellationToken.None);

//        var okResult = Assert.IsType<OkObjectResult>(result);
//        var response = Assert.IsType<ApiResponse<CampaignListResponse>>(okResult.Value);
//        Assert.Equal(2, response.Data.Page);
//        Assert.Equal(5, response.Data.PageSize);
//        Assert.Equal(15, response.Data.TotalCount);
//    }

//    #endregion

//    #region Public Get Campaign Details Tests

//    [Fact]
//    public async Task GetActiveCampaign_ReturnsActiveCampaign()
//    {
//        var campaign = CreateTestCampaign();

//        _repositoryMock
//            .Setup(r => r.GetActiveCampaignByIdAsync(1, It.IsAny<CancellationToken>()))
//            .ReturnsAsync(campaign);

//        var result = await _controller.GetActiveCampaign(1, CancellationToken.None);

//        var okResult = Assert.IsType<OkObjectResult>(result);
//        var response = Assert.IsType<ApiResponse<CampaignDetailsResponse>>(okResult.Value);
//        Assert.Equal("Test Campaign", response.Data.Name);
//        Assert.Equal(2, response.Data.Items.Count);
//    }

//    [Fact]
//    public async Task GetActiveCampaign_Returns404WhenNotActive()
//    {
//        _repositoryMock
//            .Setup(r => r.GetActiveCampaignByIdAsync(999, It.IsAny<CancellationToken>()))
//            .ReturnsAsync((Campaign)null);

//        var result = await _controller.GetActiveCampaign(999, CancellationToken.None);

//        var notFoundResult = Assert.IsType<NotFoundObjectResult>(result);
//        var response = Assert.IsType<ApiResponse<object>>(notFoundResult.Value);
//    }

//    #endregion

//    #region Admin Create Campaign Tests

//    [Fact]
//    public async Task CreateCampaign_AdminCanCreate()
//    {
//        SetupAuthorization("admin-user", "Admin");

//        var request = new CreateCampaignRequest
//        {
//            Name = "New Campaign",
//            Description = "New Description",
//            Items = new List<CampaignItemRequest>
//            {
//                new() { Description = "Item 1", Cost = 100m, DisplayOrder = 0 }
//            }
//        };

//        _repositoryMock
//            .Setup(r => r.AddAsync(It.IsAny<Campaign>(), It.IsAny<CancellationToken>()))
//            .Returns(Task.CompletedTask);

//        var result = await _controller.CreateCampaign(request, CancellationToken.None);

//        var createdResult = Assert.IsType<CreatedAtActionResult>(result);
//        var response = Assert.IsType<ApiResponse<CampaignDetailsResponse>>(createdResult.Value);
//        Assert.Equal("New Campaign", response.Data.Name);
//    }

//    [Fact]
//    public async Task CreateCampaign_SetsInitialStatusToActive()
//    {
//        SetupAuthorization("admin-user", "Admin");

//        Campaign capturedCampaign = null;

//        var request = new CreateCampaignRequest
//        {
//            Name = "New Campaign",
//            Items = new List<CampaignItemRequest>
//            {
//                new() { Description = "Item 1", Cost = 100m, DisplayOrder = 0 }
//            }
//        };

//        _repositoryMock
//            .Setup(r => r.AddAsync(It.IsAny<Campaign>(), It.IsAny<CancellationToken>()))
//            .Callback<Campaign, CancellationToken>((c, _) => { capturedCampaign = c; })
//            .Returns(Task.CompletedTask);

//        await _controller.CreateCampaign(request, CancellationToken.None);

//        Assert.NotNull(capturedCampaign);
//        Assert.Equal(CampaignStatus.Active, capturedCampaign.Status);
//    }

//    #endregion

//    #region Admin Update Campaign Tests

//    [Fact]
//    public async Task UpdateCampaign_AdminCanUpdate()
//    {
//        SetupAuthorization("admin-user", "Admin");

//        var campaign = CreateTestCampaign();
//        var request = new UpdateCampaignRequest
//        {
//            Name = "Updated Name",
//            Description = "Updated Description"
//        };

//        _repositoryMock
//            .Setup(r => r.GetCampaignByIdAsync(1, It.IsAny<CancellationToken>()))
//            .ReturnsAsync(campaign);

//        _repositoryMock
//            .Setup(r => r.UpdateAsync(It.IsAny<Campaign>(), It.IsAny<CancellationToken>()))
//            .Returns(Task.CompletedTask);

//        var result = await _controller.UpdateCampaign(1, request, CancellationToken.None);

//        var okResult = Assert.IsType<OkObjectResult>(result);
//        var response = Assert.IsType<ApiResponse<CampaignDetailsResponse>>(okResult.Value);
//        Assert.Equal("Updated Name", response.Data.Name);
//    }

//    [Fact]
//    public async Task UpdateCampaign_Returns404WhenNotFound()
//    {
//        SetupAuthorization("admin-user", "Admin");

//        var request = new UpdateCampaignRequest { Name = "Updated" };

//        _repositoryMock
//            .Setup(r => r.GetCampaignByIdAsync(999, It.IsAny<CancellationToken>()))
//            .ReturnsAsync((Campaign)null);

//        var result = await _controller.UpdateCampaign(999, request, CancellationToken.None);

//        var notFoundResult = Assert.IsType<NotFoundObjectResult>(result);
//    }

//    #endregion

//    #region Admin Status Change Tests

//    [Fact]
//    public async Task UpdateCampaignStatus_AdminCanPauseCampaign()
//    {
//        SetupAuthorization("admin-user", "Admin");

//        var campaign = CreateTestCampaign(1, CampaignStatus.Active);

//        _repositoryMock
//            .Setup(r => r.GetCampaignByIdAsync(1, It.IsAny<CancellationToken>()))
//            .ReturnsAsync(campaign);

//        _repositoryMock
//            .Setup(r => r.UpdateAsync(It.IsAny<Campaign>(), It.IsAny<CancellationToken>()))
//            .Returns(Task.CompletedTask);

//        var statusRequest = new { NewStatus = "Paused" };
//        var result = await _controller.UpdateCampaignStatus(1, statusRequest, CancellationToken.None);

//        var okResult = Assert.IsType<OkObjectResult>(result);
//        Assert.NotNull(okResult.Value);
//    }

//    [Fact]
//    public async Task UpdateCampaignStatus_RejectsInvalidTransitions()
//    {
//        SetupAuthorization("admin-user", "Admin");

//        var campaign = CreateTestCampaign(1, CampaignStatus.Completed);

//        _repositoryMock
//            .Setup(r => r.GetCampaignByIdAsync(1, It.IsAny<CancellationToken>()))
//            .ReturnsAsync(campaign);

//        var statusRequest = new { NewStatus = "Active" };
//        var result = await _controller.UpdateCampaignStatus(1, statusRequest, CancellationToken.None);

//        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result);
//    }

//    #endregion

//    #region Admin Delete Campaign Tests

//    [Fact]
//    public async Task DeleteCampaign_AdminCanDelete()
//    {
//        SetupAuthorization("admin-user", "Admin");

//        _repositoryMock
//            .Setup(r => r.DeleteAsync(1, It.IsAny<CancellationToken>()))
//            .Returns(Task.CompletedTask);

//        var result = await _controller.DeleteCampaign(1, CancellationToken.None);

//        var okResult = Assert.IsType<OkObjectResult>(result);
//        _repositoryMock.Verify(r => r.DeleteAsync(1, It.IsAny<CancellationToken>()), Times.Once);
//    }

//    #endregion

//    #region Admin List All Campaigns Tests

//    [Fact]
//    public async Task GetAllCampaigns_AdminCanViewAll()
//    {
//        SetupAuthorization("admin-user", "Admin");

//        var campaigns = new List<Campaign>
//        {
//            CreateTestCampaign(1, CampaignStatus.Active),
//            CreateTestCampaign(2, CampaignStatus.Paused),
//            CreateTestCampaign(3, CampaignStatus.Completed)
//        };

//        _repositoryMock
//            .Setup(r => r.GetCampaignsAsync(1, 10, It.IsAny<CancellationToken>()))
//            .ReturnsAsync(campaigns);

//        _repositoryMock
//            .Setup(r => r.GetCampaignsCountAsync(It.IsAny<CancellationToken>()))
//            .ReturnsAsync(3);

//        var result = await _controller.GetAllCampaigns(1, 10, CancellationToken.None);

//        var okResult = Assert.IsType<OkObjectResult>(result);
//        var response = Assert.IsType<ApiResponse<CampaignListResponse>>(okResult.Value);
//        Assert.Equal(3, response.Data.Campaigns.Count);
//    }

//    #endregion
//}
