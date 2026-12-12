using System.ComponentModel.DataAnnotations;

namespace Wrblo.SAL.Shared.DTO.Request;

public sealed class EmailVerificationRequest
{
    [Required, EmailAddress]
    public required string Email { get; set; }

    [Required, StringLength(6, MinimumLength = 6)]
    public required string Code { get; set; }
}