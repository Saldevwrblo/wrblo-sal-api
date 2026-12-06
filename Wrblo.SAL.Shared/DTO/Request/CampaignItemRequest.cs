using System.ComponentModel.DataAnnotations;

namespace Wrblo.SAL.Shared.DTO.Request;

public sealed class CampaignItemRequest
{
    [Required, StringLength(1000, MinimumLength = 1)]
    public required string Description { get; set; }

    [Range(typeof(decimal), "0.01", "79228162514264337593543950335")]
    public decimal Cost { get; set; }

    [Range(0, int.MaxValue)]
    public int DisplayOrder { get; set; }
}
