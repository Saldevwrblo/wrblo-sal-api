using System.Net.Http.Headers;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Wrblo.SAL.Core.Implementation.Repositories;

namespace Wrblo.SAL.Core.Implementation.Services;

public sealed class EmailService(
    HttpClient httpClient,
    IOptions<EmailOptions> options,
    ILogger<EmailService> logger) : IEmailService
{
    private const string ResendEmailsEndpoint = "emails";
    private readonly HttpClient _httpClient = httpClient;
    private readonly ILogger<EmailService> _logger = logger;
    private readonly EmailOptions _options = options.Value;

    public async Task SendVerificationCodeAsync(
        string recipient,
        string code,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(_options.ApiKey) || string.IsNullOrWhiteSpace(_options.From))
            {
                throw new InvalidOperationException("Resend email configuration is missing.");
            }

            var sender = string.IsNullOrWhiteSpace(_options.DisplayName)
                ? _options.From
                : $"{_options.DisplayName} <{_options.From}>";

            using var request = new HttpRequestMessage(HttpMethod.Post, ResendEmailsEndpoint)
            {
                Content = System.Net.Http.Json.JsonContent.Create(new ResendEmailRequest(
                    sender,
                    [recipient],
                    "Verify your Wrblo SAL email",
                    $"Your Wrblo SAL verification code is {code}. It expires in 15 minutes."))
            };

            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiKey);

            using var response = await _httpClient.SendAsync(request, cancellationToken);
            if (response.IsSuccessStatusCode)
            {
                return;
            }

            var error = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new HttpRequestException(
                $"Resend email request failed with status {(int)response.StatusCode}: {error}",
                null,
                response.StatusCode);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (System.Exception exception)
        {
            _logger.LogError(exception, "Failed to send verification email through Resend.");
            throw;
        }
    }

    private sealed record ResendEmailRequest(
        [property: JsonPropertyName("from")] string From,
        [property: JsonPropertyName("to")] string[] To,
        [property: JsonPropertyName("subject")] string Subject,
        [property: JsonPropertyName("text")] string Text);
}