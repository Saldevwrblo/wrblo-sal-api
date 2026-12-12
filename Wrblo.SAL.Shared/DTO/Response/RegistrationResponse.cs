namespace Wrblo.SAL.Shared.DTO.Response;

public sealed class RegistrationResponse
{
    public string UserId { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public bool RequiresEmailVerification { get; init; } = true;
}