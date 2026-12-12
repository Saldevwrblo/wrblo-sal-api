using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Wrblo.SAL.Core.Context;
using Wrblo.SAL.Core.Implementation.Repositories;
using Wrblo.SAL.Shared.Entities;

namespace Wrblo.SAL.Core.Implementation.Services;

public sealed class UserRepository(
    AppDbContext dbContext,
    ILogger<UserRepository> logger) : IUserRepository
{
    private readonly ILogger<UserRepository> _logger = logger;

    public async Task<ApplicationUser?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.Users.SingleOrDefaultAsync(
                user => user.Id == id && !user.IsDeleted,
                cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (System.Exception exception)
        {
            _logger.LogError(exception, "Failed to retrieve a user by ID.");
            throw;
        }
    }

    public async Task<ApplicationUser?> GetByEmailAsync(
        string email,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var normalizedEmail = email.Trim().ToUpperInvariant();
            return await dbContext.Users.SingleOrDefaultAsync(
                user => user.NormalizedEmail == normalizedEmail && !user.IsDeleted,
                cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (System.Exception exception)
        {
            _logger.LogError(exception, "Failed to retrieve a user by email.");
            throw;
        }
    }

    public async Task<ApplicationUser?> GetByGoogleIdAsync(
        string googleId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.Users.SingleOrDefaultAsync(
                user => user.GoogleId == googleId && !user.IsDeleted,
                cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (System.Exception exception)
        {
            _logger.LogError(exception, "Failed to retrieve a user by Google ID.");
            throw;
        }
    }

    public async Task<ApplicationUser?> GetByRefreshTokenHashAsync(
        string refreshTokenHash,
        CancellationToken cancellationToken = default) =>
        await ExecuteQueryAsync(
            "Failed to retrieve a user by refresh token hash.",
            () => dbContext.Users.SingleOrDefaultAsync(
                user => user.RefreshToken == refreshTokenHash && !user.IsDeleted,
                cancellationToken),
            cancellationToken);

    public async Task AddAsync(ApplicationUser user, CancellationToken cancellationToken = default)
    {
        try
        {
            dbContext.Users.Add(user);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (System.Exception exception)
        {
            _logger.LogError(exception, "Failed to add a user.");
            throw;
        }
    }

    public async Task UpdateAsync(ApplicationUser user, CancellationToken cancellationToken = default)
    {
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (System.Exception exception)
        {
            _logger.LogError(exception, "Failed to update a user.");
            throw;
        }
    }

    private async Task<T> ExecuteQueryAsync<T>(
        string operation,
        Func<Task<T>> query,
        CancellationToken cancellationToken)
    {
        try
        {
            return await query();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (System.Exception exception)
        {
            _logger.LogError(exception, operation);
            throw;
        }
    }
}