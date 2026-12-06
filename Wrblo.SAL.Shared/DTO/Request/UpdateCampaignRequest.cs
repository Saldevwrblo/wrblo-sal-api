using System.ComponentModel.DataAnnotations;
using Wrblo.SAL.Shared.Entities;

namespace Wrblo.SAL.Shared.DTO.Request;

public sealed class UpdateCampaignRequest
{
    [StringLength(200, MinimumLength = 1)]
    public string? Name { get; set; }

    [StringLength(4000)]
    public string? Description { get; set; }

    public List<CampaignItemRequest>? Items { get; set; }

    public CampaignStatus? Status { get; set; }
}
