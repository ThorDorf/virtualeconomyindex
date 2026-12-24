using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Notifications.Delivery;

namespace VirtualEconomyIndex.Notifications.Channels.Email;

/// <summary>
/// Sends through Resend: <c>POST /emails</c> with an <c>Idempotency-Key</c>, so an attempt repeated within 24 hours reaches the
/// reader once (https://resend.com/docs/api-reference/emails/send-email, read 2026-12-22). It does not retry by itself: the
/// queue does.
/// </summary>
public sealed class ResendEmailTransport(HttpClient httpClient, IOptions<EmailOptions> options) : IEmailTransport
{
    private const string EmailsPath = "emails";
    private const string IdempotencyKeyHeaderName = "Idempotency-Key";

    public async Task<NotificationSendResult> SendAsync(NotificationMessage message, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(message);

        var settings = options.Value;
        using var request = new HttpRequestMessage(HttpMethod.Post, EmailsPath)
        {
            Content = JsonContent.Create(new ResendEmail(
                $"{settings.FromName} <{(message.UnsubscribeUrl is null ? settings.FromAddress : settings.MarketingFromAddress)}>",
                [message.RecipientAddress],
                message.Subject,
                message.HtmlBody,
                message.TextBody,
                settings.ReplyToAddress,
                message.UnsubscribeUrl is null ? null : UnsubscribeHeaders(message.UnsubscribeUrl))),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.Resend.ApiKey);
        if (message.DeduplicationKey.Length > 0)
        {
            request.Headers.Add(IdempotencyKeyHeaderName, Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(message.DeduplicationKey))));
        }

        try
        {
            using var response = await httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
            if (response.IsSuccessStatusCode)
            {
                return NotificationSendResult.Sent;
            }

            var errorName = await ReadErrorNameAsync(response, cancellationToken).ConfigureAwait(false);
            return new NotificationSendResult(Classify(response.StatusCode), $"Resend answered {(int)response.StatusCode} {errorName}".TrimEnd());
        }
        catch (HttpRequestException exception)
        {
            return new NotificationSendResult(NotificationSendStatus.TransientFailure, $"Resend could not be reached: {exception.HttpRequestError}");
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new NotificationSendResult(NotificationSendStatus.TransientFailure, "Resend did not answer in time");
        }
    }

    /// <summary>A refused key, an unverified domain and a used-up quota are our own problem, never the reader's.</summary>
    /// <summary>The unsubscribe button of the mail program (RFC 8058): it sends a POST to the address, nobody has to open a page.</summary>
    private static Dictionary<string, string> UnsubscribeHeaders(string address) => new()
    {
        ["List-Unsubscribe"] = $"<{address}>",
        ["List-Unsubscribe-Post"] = "List-Unsubscribe=One-Click",
    };

    private static NotificationSendStatus Classify(HttpStatusCode statusCode) => statusCode switch
    {
        HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden or HttpStatusCode.TooManyRequests => NotificationSendStatus.ProviderUnavailable,
        HttpStatusCode.BadRequest or HttpStatusCode.UnprocessableEntity => NotificationSendStatus.PermanentFailure,
        _ => NotificationSendStatus.TransientFailure,
    };

    /// <summary>Only the name of the error: its message can repeat the address.</summary>
    private static async Task<string> ReadErrorNameAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            var error = await response.Content.ReadFromJsonAsync<ResendError>(cancellationToken).ConfigureAwait(false);
            return error?.Name is { Length: > 0 and <= 64 } name && name.All(character => char.IsAsciiLetterLower(character) || character == '_') ? name : string.Empty;
        }
        catch (JsonException)
        {
            return string.Empty;
        }
    }

    private sealed record ResendEmail(
        [property: JsonPropertyName("from")] string From,
        [property: JsonPropertyName("to")] IReadOnlyList<string> To,
        [property: JsonPropertyName("subject")] string Subject,
        [property: JsonPropertyName("html")] string Html,
        [property: JsonPropertyName("text")] string Text,
        [property: JsonPropertyName("reply_to")] string ReplyTo,
        [property: JsonPropertyName("headers"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyDictionary<string, string>? Headers);

    private sealed record ResendError([property: JsonPropertyName("name")] string? Name);
}
