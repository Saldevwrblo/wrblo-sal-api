namespace Wrblo.SAL.Core.Implementation.Repositories;

public interface IEmailService
{
    Task SendVerificationCodeAsync(string recipient, string code, CancellationToken cancellationToken = default);
}