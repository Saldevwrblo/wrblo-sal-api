using Google.Apis.Auth;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Security.Cryptography;
using System.Text;
using Wrblo.SAL.Core.Implementation.Repositories;
using Wrblo.SAL.Shared.DTO.Request;
using Wrblo.SAL.Shared.DTO.Response;
using Wrblo.SAL.Shared.Entities;
using Wrblo.SAL.Shared.ViewModels;

namespace Wrblo.SAL.Core.Implementation.Services;

public sealed class UserManager(
    IUserRepository userRepository,
    IPasswordHasher<ApplicationUser> passwordHasher,
    IJwtTokenService tokenService,
    IOptions<GoogleOptions> googleOptions,
    IEmailService emailService,
    ILogger<UserManager> logger) : IUserManager
{
    private readonly GoogleOptions _googleOptions = googleOptions.Value;
    private readonly ILogger<UserManager> _logger = logger;

    public async Task<ApiResponse<RegistrationResponse>> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
        var email = NormalizeEmail(request.Email);
        if (await userRepository.GetByEmailAsync(email, cancellationToken) is not null)
        {
            return ApiResponse<RegistrationResponse>.Conflict("An account with this email already exists.");
        }

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid().ToString(),
            UserName = email,
            NormalizedUserName = email.ToUpperInvariant(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Password = string.Empty,
            Role = Roles.User,
            CreatedOn = DateTime.UtcNow,
            IsEmailVerified = false
        };
        user.PasswordHash = passwordHasher.HashPassword(user, request.Password);

        var verificationCode = SetVerificationCode(user);
        await userRepository.AddAsync(user, cancellationToken);
        await emailService.SendVerificationCodeAsync(email, verificationCode, cancellationToken);

        return ApiResponse<RegistrationResponse>.Created(new RegistrationResponse
        {
            UserId = user.Id,
            Email = email
        }, "Registration successful. Check your email for the verification code.");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (System.Exception exception)
        {
            _logger.LogError(exception, "Registration failed.");
            throw;
        }
    }

    public async Task<ApiResponse<bool>> VerifyEmailAsync(
        EmailVerificationRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
        var user = await userRepository.GetByEmailAsync(NormalizeEmail(request.Email), cancellationToken);
        if (user is null || user.IsEmailVerified)
        {
            return ApiResponse<bool>.BadRequest("The verification code is invalid or has expired.");
        }

        if (user.EmailVerificationCodeExpiresAt <= DateTime.UtcNow ||
            !VerifyCode(request.Code, user.EmailVerificationCodeHash))
        {
            return ApiResponse<bool>.BadRequest("The verification code is invalid or has expired.");
        }

        user.IsEmailVerified = true;
        user.EmailVerificationCodeHash = null;
        user.EmailVerificationCodeExpiresAt = null;
        user.ModifiedOn = DateTime.UtcNow;
        await userRepository.UpdateAsync(user, cancellationToken);

        return ApiResponse<bool>.Success(true, "Email verified successfully.");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (System.Exception exception)
        {
            _logger.LogError(exception, "Email verification failed.");
            throw;
        }
    }

    public async Task<ApiResponse<bool>> ResendVerificationCodeAsync(
        ResendVerificationRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
        var user = await userRepository.GetByEmailAsync(NormalizeEmail(request.Email), cancellationToken);
        if (user is null || user.IsEmailVerified)
        {
            return ApiResponse<bool>.BadRequest("The verification code cannot be sent for this account.");
        }

        var verificationCode = SetVerificationCode(user);
        await userRepository.UpdateAsync(user, cancellationToken);
        await emailService.SendVerificationCodeAsync(user.Email!, verificationCode, cancellationToken);

        return ApiResponse<bool>.Success(true, "A new verification code has been sent.");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (System.Exception exception)
        {
            _logger.LogError(exception, "Resending the verification code failed.");
            throw;
        }
    }

    public async Task<ApiResponse<LoginResponse>> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
        var user = await userRepository.GetByEmailAsync(request.Username, cancellationToken);
        if (user is null || string.IsNullOrWhiteSpace(user.PasswordHash))
        {
            return ApiResponse<LoginResponse>.Unauthorized("Invalid email or password.");
        }

        if (!user.IsEmailVerified)
        {
            return ApiResponse<LoginResponse>.Unauthorized("Please verify your email before signing in.");
        }

        var verification = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (verification == PasswordVerificationResult.Failed)
        {
            return ApiResponse<LoginResponse>.Unauthorized("Invalid email or password.");
        }

        if (verification == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = passwordHasher.HashPassword(user, request.Password);
        }

        return await CreateTokenResponseAsync(user, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (System.Exception exception)
        {
            _logger.LogError(exception, "Password login failed.");
            throw;
        }
    }

    public async Task<ApiResponse<LoginResponse>> LoginWithGoogleAsync(
        GoogleLoginRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
        var audienceIds = _googleOptions.GetAudienceIds();
        if (audienceIds.Count == 0)
        {
            return ApiResponse<LoginResponse>.Fail("Google authentication is not configured.");
        }

        GoogleJsonWebSignature.Payload payload;
        try
        {
            payload = await GoogleJsonWebSignature.ValidateAsync(
                request.IdToken,
                new GoogleJsonWebSignature.ValidationSettings
                {
                    Audience = audienceIds
                });
        }
        catch (InvalidJwtException)
        {
            return ApiResponse<LoginResponse>.Unauthorized("The Google ID token is invalid or expired.");
        }

        if (!payload.EmailVerified || string.IsNullOrWhiteSpace(payload.Email))
        {
            return ApiResponse<LoginResponse>.Unauthorized("The Google account email is not verified.");
        }

        var user = await userRepository.GetByGoogleIdAsync(payload.Subject, cancellationToken)
            ?? await userRepository.GetByEmailAsync(payload.Email, cancellationToken);

        if (user is null)
        {
            user = new ApplicationUser
            {
                Id = Guid.NewGuid().ToString(),
                UserName = NormalizeEmail(payload.Email),
                NormalizedUserName = NormalizeEmail(payload.Email).ToUpperInvariant(),
                Email = NormalizeEmail(payload.Email),
                NormalizedEmail = NormalizeEmail(payload.Email).ToUpperInvariant(),
                FirstName = payload.GivenName ?? string.Empty,
                LastName = payload.FamilyName ?? string.Empty,
                Password = string.Empty,
                GoogleId = payload.Subject,
                Role = Roles.User,
                IsEmailVerified = true,
                CreatedOn = DateTime.UtcNow
            };

            return await CreateTokenResponseAsync(user, cancellationToken, addUser: true);
        }

        user.GoogleId = payload.Subject;
        user.IsEmailVerified = true;
        if (string.IsNullOrWhiteSpace(user.FirstName))
        {
            user.FirstName = payload.GivenName ?? string.Empty;
        }

        if (string.IsNullOrWhiteSpace(user.LastName))
        {
            user.LastName = payload.FamilyName ?? string.Empty;
        }

        return await CreateTokenResponseAsync(user, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (System.Exception exception)
        {
            _logger.LogError(exception, "Google login failed.");
            throw;
        }
    }

    public async Task<ApiResponse<LoginResponse>> RefreshAsync(
        RefreshTokenRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
        var refreshTokenHash = tokenService.HashRefreshToken(request.RefreshToken);
        var user = await userRepository.GetByRefreshTokenHashAsync(refreshTokenHash, cancellationToken);
        if (user is null || user.RefreshTokenExpiryTime <= DateTime.UtcNow)
        {
            return ApiResponse<LoginResponse>.Unauthorized("The refresh token is invalid or expired.");
        }

        return await CreateTokenResponseAsync(user, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (System.Exception exception)
        {
            _logger.LogError(exception, "Token refresh failed.");
            throw;
        }
    }

    public async Task<ApiResponse<UserResponse>> GetCurrentUserAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        try
        {
        var user = await userRepository.GetByIdAsync(userId, cancellationToken);
        return user is null
            ? ApiResponse<UserResponse>.NotFound("User not found.")
            : ApiResponse<UserResponse>.Success(ToUserResponse(user));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (System.Exception exception)
        {
            _logger.LogError(exception, "Current user lookup failed.");
            throw;
        }
    }

    private async Task<ApiResponse<LoginResponse>> CreateTokenResponseAsync(
        ApplicationUser user,
        CancellationToken cancellationToken,
        bool addUser = false)
    {
        var tokenPair = tokenService.CreateTokens(user);
        user.RefreshToken = tokenPair.RefreshTokenHash;
        user.RefreshTokenExpiryTime = tokenPair.Response.RefreshTokenExpiresAt;
        user.ModifiedOn = DateTime.UtcNow;

        if (addUser)
        {
            await userRepository.AddAsync(user, cancellationToken);
        }
        else
        {
            await userRepository.UpdateAsync(user, cancellationToken);
        }

        return ApiResponse<LoginResponse>.Success(tokenPair.Response);
    }

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    private static string SetVerificationCode(ApplicationUser user)
    {
        var code = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
        user.EmailVerificationCodeHash = HashCode(code);
        user.EmailVerificationCodeExpiresAt = DateTime.UtcNow.AddMinutes(15);
        return code;
    }

    private static bool VerifyCode(string code, string? expectedHash) =>
        expectedHash is not null &&
        CryptographicOperations.FixedTimeEquals(
            Convert.FromHexString(expectedHash),
            SHA256.HashData(Encoding.UTF8.GetBytes(code.Trim())));

    private static string HashCode(string code) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(code)));

    private static UserResponse ToUserResponse(ApplicationUser user) => new()
    {
        Id = user.Id,
        Email = user.Email ?? string.Empty,
        UserName = user.UserName ?? string.Empty,
        FirstName = user.FirstName,
        LastName = user.LastName,
        Role = user.Role.ToString()
    };
}