namespace Wrblo.SAL.Core.Implementation.Payment;

/// <summary>
/// Exception raised when payment provider operations fail.
/// </summary>
public sealed class PaymentProviderException : InvalidOperationException
{
    public PaymentProviderException(string message) : base(message)
    {
    }

    public PaymentProviderException(string message, System.Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>
    /// Gets the provider-specific error code or reason.
    /// </summary>
    public string? ErrorCode { get; init; }

    /// <summary>
    /// Gets the provider-specific error message.
    /// </summary>
    public string? ErrorMessage { get; init; }

    /// <summary>
    /// Gets the HTTP status code if applicable.
    /// </summary>
    public int? HttpStatusCode { get; init; }

    /// <summary>
    /// Creates a PaymentProviderException with provider-specific details.
    /// </summary>
    public static PaymentProviderException Create(
        string message,
        string? errorCode = null,
        string? errorMessage = null,
        int? httpStatusCode = null,
        System.Exception? innerException = null)
    {
        return new PaymentProviderException(message, innerException ?? new System.Exception())
        {
            ErrorCode = errorCode,
            ErrorMessage = errorMessage,
            HttpStatusCode = httpStatusCode
        };
    }
}
