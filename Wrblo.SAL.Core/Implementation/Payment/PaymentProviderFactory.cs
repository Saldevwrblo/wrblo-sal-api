using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Wrblo.SAL.Shared.ViewModels;

namespace Wrblo.SAL.Core.Implementation.Payment;

public sealed class PaymentProviderFactory(
    IServiceProvider serviceProvider,
    IOptions<PaymentProviderOptions> options,
    ILogger<PaymentProviderFactory> logger) : IPaymentProviderFactory
{
    public IPaymentProvider GetProvider(string providerName)
    {
        return providerName.ToLowerInvariant() switch
        {
            "stripe" => serviceProvider.GetService(typeof(StripePaymentProvider)) as StripePaymentProvider
                ?? throw new InvalidOperationException("StripePaymentProvider not registered in DI container."),
            _ => throw new InvalidOperationException($"Unsupported payment provider: {providerName}"),
        };
    }
}

public interface IPaymentProviderFactory
{
    IPaymentProvider GetProvider(string providerName);
}
