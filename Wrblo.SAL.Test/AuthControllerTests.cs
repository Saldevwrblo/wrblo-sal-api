using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;
using Wrblo_SAL.Controllers;
using Wrblo.SAL.Core.Implementation.Repositories;
using Wrblo.SAL.Shared.DTO.Request;
using Wrblo.SAL.Shared.DTO.Response;
using Wrblo.SAL.Shared.ViewModels;

namespace Wrblo.SAL.Test;

public sealed class AuthControllerTests
{
    private readonly Mock<IUserManager> userManager = new();
    private readonly AuthController controller;

    public AuthControllerTests()
    {
        controller = new AuthController(userManager.Object);
    }

    [Fact]
    public async Task Register_ReturnsCreatedResponse()
    {
        var request = new RegisterRequest
        {
            Email = "user@example.com",
            Password = "Password123!",
            FirstName = "Test",
            LastName = "User"
        };
        userManager
            .Setup(manager => manager.RegisterAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ApiResponse<RegistrationResponse>.Created(new RegistrationResponse
            {
                UserId = "user-id",
                Email = request.Email
            }));

        var result = await controller.Register(request, CancellationToken.None);

        var objectResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(ApiResponseCode.Created, objectResult.StatusCode);
        Assert.IsType<ApiResponse<RegistrationResponse>>(objectResult.Value);
    }

    [Fact]
    public async Task VerifyOtp_ReturnsBadRequestWhenCodeIsInvalid()
    {
        var request = new EmailVerificationRequest
        {
            Email = "user@example.com",
            Code = "123456"
        };
        userManager
            .Setup(manager => manager.VerifyEmailAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ApiResponse<bool>.BadRequest("The verification code is invalid or has expired."));

        var result = await controller.VerifyOtp(request, CancellationToken.None);

        var objectResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(ApiResponseCode.BadRequest, objectResult.StatusCode);
    }

    [Fact]
    public async Task ResendVerification_ReturnsSuccess()
    {
        var request = new ResendVerificationRequest { Email = "user@example.com" };
        userManager
            .Setup(manager => manager.ResendVerificationCodeAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ApiResponse<bool>.Success(true));

        var result = await controller.ResendVerification(request, CancellationToken.None);

        var objectResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(ApiResponseCode.Success, objectResult.StatusCode);
    }

    [Fact]
    public async Task Me_ReturnsUnauthorizedWhenUserClaimIsMissing()
    {
        var result = await controller.Me(CancellationToken.None);

        var objectResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(ApiResponseCode.Unauthorized, objectResult.StatusCode);
        userManager.Verify(
            manager => manager.GetCurrentUserAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }
}
