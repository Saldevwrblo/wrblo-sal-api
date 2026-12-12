using System.ComponentModel.DataAnnotations;

namespace Wrblo.SAL.Shared.DTO.Request;

public sealed class ResendVerificationRequest
{
    [Required, EmailAddress]
    public required string Email { get; set; }
}