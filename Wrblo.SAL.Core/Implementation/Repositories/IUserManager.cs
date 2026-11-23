using Wrblo.SAL.Shared.DTO.Request;
using Wrblo.SAL.Shared.DTO.Response;
using Wrblo.SAL.Shared.ViewModels;

namespace Wrblo.SAL.Core.Implementation.Repositories;

public interface IUserManager
{
    Task<ApiResponse<RegistrationResponse>> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default);
    Task<ApiResponse<bool>> VerifyEmailAsync(EmailVerificationRequest request, CancellationToken cancellationToken = default);
    Task<ApiResponse<bool>> ResendVerificationCodeAsync(ResendVerificationRequest request, CancellationToken cancellationToken = default);
    Task<ApiResponse<LoginResponse>> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);
    Task<ApiResponse<LoginResponse>> LoginWithGoogleAsync(GoogleLoginRequest request, CancellationToken cancellationToken = default);
    Task<ApiResponse<LoginResponse>> RefreshAsync(RefreshTokenRequest request, CancellationToken cancellationToken = default);
    Task<ApiResponse<UserResponse>> GetCurrentUserAsync(string userId, CancellationToken cancellationToken = default);
}