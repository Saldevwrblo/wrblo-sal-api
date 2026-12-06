using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wrblo.SAL.Core.Implementation.Repositories;
using Wrblo.SAL.Shared.DTO.Request;
using Wrblo.SAL.Shared.DTO.Response;
using Wrblo.SAL.Shared.ViewModels;

namespace Wrblo_SAL.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class CampaignController(
    ICampaignRepository campaignRepository,
    ILogger<CampaignController> logger) : ControllerBase
{
    /// <summary>
    /// Get all active campaigns (public endpoint, paginated).
    /// </summary>
    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> ListActiveCampaigns(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var campaigns = await campaignRepository.GetActiveCampaignsAsync(page, pageSize, cancellationToken);
            var totalCount = await campaignRepository.GetActiveCampaignsCountAsync(cancellationToken);

            var campaignSummaries = campaigns
                .Select(c => new CampaignSummaryResponse
                {
                    Id = c.Id,
                    Name = c.Name,
                    TotalCost = c.TotalCost,
                    TotalDonated = c.TotalDonated,
                    Status = c.Status,
                    AcceptsDonations = c.AcceptsDonations
                })
                .ToList();

            var response = new CampaignListResponse
            {
                Campaigns = campaignSummaries.AsReadOnly(),
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount
            };

            return Ok(ApiResponse<CampaignListResponse>.Success(response));
        }
        catch (System.Exception exception)
        {
            logger.LogError(exception, "Failed to list active campaigns.");
            return StatusCode(ApiResponseCode.InternalServerError);
        }
    }

    /// <summary>
    /// Get active campaign details by ID (public endpoint).
    /// </summary>
    [AllowAnonymous]
    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetActiveCampaign(
        long id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var campaign = await campaignRepository.GetActiveCampaignByIdAsync(id, cancellationToken);
            if (campaign is null)
            {
                return NotFound(ApiResponse<object>.NotFound("Campaign not found or is not active."));
            }

            var items = campaign.Items
                .Where(i => !i.IsDeleted)
                .OrderBy(i => i.DisplayOrder)
                .Select(i => new CampaignItemResponse
                {
                    Id = i.Id,
                    Description = i.Description,
                    Cost = i.Cost,
                    DisplayOrder = i.DisplayOrder
                })
                .ToList();

            var response = new CampaignDetailsResponse
            {
                Id = campaign.Id,
                Name = campaign.Name,
                Description = campaign.Description,
                TotalCost = campaign.TotalCost,
                TotalDonated = campaign.TotalDonated,
                Status = campaign.Status,
                AcceptsDonations = campaign.AcceptsDonations,
                Items = items.AsReadOnly(),
                CreatedOn = campaign.CreatedOn
            };

            return Ok(ApiResponse<CampaignDetailsResponse>.Success(response));
        }
        catch (System.Exception exception)
        {
            logger.LogError(exception, "Failed to retrieve active campaign {CampaignId}.", id);
            return StatusCode(ApiResponseCode.InternalServerError);
        }
    }

    /// <summary>
    /// Create a new campaign (admin/superadmin only).
    /// </summary>
    [Authorize(Policy = "AdminOnly")]
    [HttpPost]
    public async Task<IActionResult> CreateCampaign(
        CreateCampaignRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var campaign = new Wrblo.SAL.Shared.Entities.Campaign
            {
                Name = request.Name,
                Description = request.Description,
                TotalCost = request.Items.Sum(i => i.Cost),
                CreatedOn = DateTime.UtcNow
            };

            var items = request.Items
                .Select((item, index) => new Wrblo.SAL.Shared.Entities.CampaignItem
                {
                    Description = item.Description,
                    Cost = item.Cost,
                    DisplayOrder = item.DisplayOrder,
                    CreatedOn = DateTime.UtcNow
                })
                .ToList();

            campaign.Items = items;

            await campaignRepository.AddAsync(campaign, cancellationToken);

            var response = new CampaignDetailsResponse
            {
                Id = campaign.Id,
                Name = campaign.Name,
                Description = campaign.Description,
                TotalCost = campaign.TotalCost,
                TotalDonated = campaign.TotalDonated,
                Status = campaign.Status,
                AcceptsDonations = campaign.AcceptsDonations,
                Items = items
                    .Select(i => new CampaignItemResponse
                    {
                        Id = i.Id,
                        Description = i.Description,
                        Cost = i.Cost,
                        DisplayOrder = i.DisplayOrder
                    })
                    .ToList()
                    .AsReadOnly(),
                CreatedOn = campaign.CreatedOn
            };

            return CreatedAtAction(nameof(GetActiveCampaign), new { id = campaign.Id }, ApiResponse<CampaignDetailsResponse>.Success(response));
        }
        catch (System.Exception exception)
        {
            logger.LogError(exception, "Failed to create campaign.");
            return StatusCode(
                ApiResponseCode.InternalServerError,
                ApiResponse<object>.Fail("Failed to create campaign."));
        }
    }

    /// <summary>
    /// Update campaign details and items (admin/superadmin only).
    /// </summary>
    [Authorize(Policy = "AdminOnly")]
    [HttpPut("{id:long}")]
    public async Task<IActionResult> UpdateCampaign(
        long id,
        UpdateCampaignRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var campaign = await campaignRepository.GetCampaignByIdAsync(id, cancellationToken);
            if (campaign is null)
            {
                return NotFound(ApiResponse<object>.NotFound("Campaign not found."));
            }

            if (!string.IsNullOrWhiteSpace(request.Name))
            {
                campaign.Name = request.Name;
            }

            if (!string.IsNullOrWhiteSpace(request.Description))
            {
                campaign.Description = request.Description;
            }

            if (request.Items is not null && request.Items.Count > 0)
            {
                // Soft-delete existing items
                foreach (var item in campaign.Items.Where(i => !i.IsDeleted))
                {
                    item.IsDeleted = true;
                    item.DeletedOn = DateTime.UtcNow;
                }

                // Add new items
                var newItems = request.Items
                    .Select((item, index) => new Wrblo.SAL.Shared.Entities.CampaignItem
                    {
                        CampaignId = campaign.Id,
                        Description = item.Description,
                        Cost = item.Cost,
                        DisplayOrder = item.DisplayOrder,
                        CreatedOn = DateTime.UtcNow
                    })
                    .ToList();

                foreach (var item in newItems)
                {
                    campaign.Items.Add(item);
                }

                // Recalculate total cost
                campaign.TotalCost = newItems.Sum(i => i.Cost);
            }

            campaign.ModifiedOn = DateTime.UtcNow;
            await campaignRepository.UpdateAsync(campaign, cancellationToken);

            var items = campaign.Items
                .Where(i => !i.IsDeleted)
                .OrderBy(i => i.DisplayOrder)
                .Select(i => new CampaignItemResponse
                {
                    Id = i.Id,
                    Description = i.Description,
                    Cost = i.Cost,
                    DisplayOrder = i.DisplayOrder
                })
                .ToList();

            var response = new CampaignDetailsResponse
            {
                Id = campaign.Id,
                Name = campaign.Name,
                Description = campaign.Description,
                TotalCost = campaign.TotalCost,
                TotalDonated = campaign.TotalDonated,
                Status = campaign.Status,
                AcceptsDonations = campaign.AcceptsDonations,
                Items = items.AsReadOnly(),
                CreatedOn = campaign.CreatedOn
            };

            return Ok(ApiResponse<CampaignDetailsResponse>.Success(response));
        }
        catch (System.Exception exception)
        {
            logger.LogError(exception, "Failed to update campaign {CampaignId}.", id);
            return StatusCode(
                ApiResponseCode.InternalServerError,
                ApiResponse<object>.Fail("Failed to update campaign."));
        }
    }

    /// <summary>
    /// Change campaign status (admin/superadmin only).
    /// </summary>
    [Authorize(Policy = "AdminOnly")]
    [HttpPatch("{id:long}/status")]
    public async Task<IActionResult> UpdateCampaignStatus(
        long id,
        [FromBody] UpdateCampaignStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var campaign = await campaignRepository.GetCampaignByIdAsync(id, cancellationToken);
            if (campaign is null)
            {
                return NotFound(ApiResponse<object>.NotFound("Campaign not found."));
            }

            try
            {
                switch (request.Status)
                {
                    case Wrblo.SAL.Shared.Entities.CampaignStatus.Active:
                        campaign.Activate();
                        break;
                    case Wrblo.SAL.Shared.Entities.CampaignStatus.Paused:
                        campaign.Pause();
                        break;
                    case Wrblo.SAL.Shared.Entities.CampaignStatus.Completed:
                        campaign.Complete();
                        break;
                }

                campaign.ModifiedOn = DateTime.UtcNow;
                await campaignRepository.UpdateAsync(campaign, cancellationToken);

                var response = new CampaignSummaryResponse
                {
                    Id = campaign.Id,
                    Name = campaign.Name,
                    TotalCost = campaign.TotalCost,
                    TotalDonated = campaign.TotalDonated,
                    Status = campaign.Status,
                    AcceptsDonations = campaign.AcceptsDonations
                };

                return Ok(ApiResponse<CampaignSummaryResponse>.Success(response));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse<object>.BadRequest(ex.Message));
            }
        }
        catch (System.Exception exception)
        {
            logger.LogError(exception, "Failed to update campaign status for {CampaignId}.", id);
            return StatusCode(
                ApiResponseCode.InternalServerError,
                ApiResponse<object>.Fail("Failed to update campaign status."));
        }
    }

    /// <summary>
    /// Get all campaigns including paused/completed (admin/superadmin only, paginated).
    /// </summary>
    [Authorize(Policy = "AdminOnly")]
    [HttpGet("admin/all")]
    public async Task<IActionResult> ListAllCampaigns(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var campaigns = await campaignRepository.GetCampaignsAsync(page, pageSize, cancellationToken);
            var totalCount = await campaignRepository.GetCampaignsCountAsync(cancellationToken);

            var campaignSummaries = campaigns
                .Select(c => new CampaignSummaryResponse
                {
                    Id = c.Id,
                    Name = c.Name,
                    TotalCost = c.TotalCost,
                    TotalDonated = c.TotalDonated,
                    Status = c.Status,
                    AcceptsDonations = c.AcceptsDonations
                })
                .ToList();

            var response = new CampaignListResponse
            {
                Campaigns = campaignSummaries.AsReadOnly(),
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount
            };

            return Ok(ApiResponse<CampaignListResponse>.Success(response));
        }
        catch (System.Exception exception)
        {
            logger.LogError(exception, "Failed to list all campaigns.");
            return StatusCode(
                ApiResponseCode.InternalServerError,
                ApiResponse<object>.Fail("Failed to retrieve campaigns."));
        }
    }

    /// <summary>
    /// Get campaign by ID including paused/completed (admin/superadmin only).
    /// </summary>
    [Authorize(Policy = "AdminOnly")]
    [HttpGet("admin/{id:long}")]
    public async Task<IActionResult> GetCampaign(
        long id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var campaign = await campaignRepository.GetCampaignByIdAsync(id, cancellationToken);
            if (campaign is null)
            {
                return NotFound(ApiResponse<object>.NotFound("Campaign not found."));
            }

            var items = campaign.Items
                .Where(i => !i.IsDeleted)
                .OrderBy(i => i.DisplayOrder)
                .Select(i => new CampaignItemResponse
                {
                    Id = i.Id,
                    Description = i.Description,
                    Cost = i.Cost,
                    DisplayOrder = i.DisplayOrder
                })
                .ToList();

            var response = new CampaignDetailsResponse
            {
                Id = campaign.Id,
                Name = campaign.Name,
                Description = campaign.Description,
                TotalCost = campaign.TotalCost,
                TotalDonated = campaign.TotalDonated,
                Status = campaign.Status,
                AcceptsDonations = campaign.AcceptsDonations,
                Items = items.AsReadOnly(),
                CreatedOn = campaign.CreatedOn
            };

            return Ok(ApiResponse<CampaignDetailsResponse>.Success(response));
        }
        catch (System.Exception exception)
        {
            logger.LogError(exception, "Failed to retrieve campaign {CampaignId}.", id);
            return StatusCode(
                ApiResponseCode.InternalServerError,
                ApiResponse<object>.Fail("Failed to retrieve campaign."));
        }
    }

    /// <summary>
    /// Delete campaign (soft-delete, admin/superadmin only).
    /// </summary>
    [Authorize(Policy = "AdminOnly")]
    [HttpDelete("{id:long}")]
    public async Task<IActionResult> DeleteCampaign(
        long id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var deleted = await campaignRepository.DeleteAsync(id, cancellationToken);
            if (!deleted)
            {
                return NotFound(ApiResponse<object>.NotFound("Campaign not found."));
            }

            return Ok(ApiResponse<object>.Success(new { message = "Campaign deleted successfully." }));
        }
        catch (System.Exception exception)
        {
            logger.LogError(exception, "Failed to delete campaign {CampaignId}.", id);
            return StatusCode(
                ApiResponseCode.InternalServerError,
                ApiResponse<object>.Fail("Failed to delete campaign."));
        }
    }
}

/// <summary>
/// Request to update campaign status.
/// </summary>
public sealed class UpdateCampaignStatusRequest
{
    public required Wrblo.SAL.Shared.Entities.CampaignStatus Status { get; init; }
}
