using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Notifications.Channels.Email;
using VirtualEconomyIndex.Notifications.Delivery;

namespace VirtualEconomyIndex.Notifications.Tests.Channels;

/// <summary>Resend is never called: a handler plays its documented answers.</summary>
public sealed class ResendEmailTransportTests
{
    private static readonly NotificationMessage Message = new("visitor@example.test", "Subject", "Text", "<p>Html</p>", "alert:1:20261222");

    [Fact]
    public async Task ItSendsTheDocumentedRequest()
    {
        using var handler = new AnswerHandler(HttpStatusCode.OK, """{"id":"1"}""");

        var result = await SendAsync(handler);

        Assert.Equal(NotificationSendStatus.Sent, result.Status);
        Assert.Equal("https://api.resend.com/emails", handler.Address);
        Assert.Equal("Bearer test-key", handler.Authorization);
        Assert.InRange(handler.IdempotencyKey!.Length, 1, 256);
        using var body = JsonDocument.Parse(handler.Body!);
        Assert.Equal("Virtual Economy Index <alerts@virtualeconomyindex.com>", body.RootElement.GetProperty("from").GetString());
        Assert.Equal("visitor@example.test", body.RootElement.GetProperty("to")[0].GetString());
        Assert.Equal("contact@virtualeconomyindex.com", body.RootElement.GetProperty("reply_to").GetString());
        Assert.Equal("<p>Html</p>", body.RootElement.GetProperty("html").GetString());
        Assert.Equal("Text", body.RootElement.GetProperty("text").GetString());
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, NotificationSendStatus.ProviderUnavailable)]
    [InlineData(HttpStatusCode.Forbidden, NotificationSendStatus.ProviderUnavailable)]
    [InlineData(HttpStatusCode.TooManyRequests, NotificationSendStatus.ProviderUnavailable)]
    [InlineData(HttpStatusCode.UnprocessableEntity, NotificationSendStatus.PermanentFailure)]
    [InlineData(HttpStatusCode.InternalServerError, NotificationSendStatus.TransientFailure)]
    public async Task AnErrorTellsWhetherToTryAgainAndNeverHoldsTheAddress(HttpStatusCode statusCode, NotificationSendStatus expected)
    {
        using var handler = new AnswerHandler(statusCode, """{"name":"some_error","message":"visitor@example.test is wrong"}""");

        var result = await SendAsync(handler);

        Assert.Equal(expected, result.Status);
        Assert.Contains("some_error", result.Error, StringComparison.Ordinal);
        Assert.DoesNotContain("visitor@example.test", result.Error, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AnUnreachableProviderIsTriedAgain()
    {
        using var handler = new AnswerHandler(null, string.Empty);

        Assert.Equal(NotificationSendStatus.TransientFailure, (await SendAsync(handler)).Status);
    }

    private static async Task<NotificationSendResult> SendAsync(AnswerHandler handler)
    {
        using var client = new HttpClient(handler, disposeHandler: false) { BaseAddress = new Uri("https://api.resend.com/") };
        var options = Options.Create(new EmailOptions
        {
            Provider = EmailProvider.Resend,
            FromAddress = "alerts@virtualeconomyindex.com",
            FromName = "Virtual Economy Index",
            ReplyToAddress = "contact@virtualeconomyindex.com",
            Resend = new ResendOptions { ApiKey = "test-key", BaseUrl = "https://api.resend.com/" },
        });
        return await new ResendEmailTransport(client, options).SendAsync(Message, CancellationToken.None);
    }

    private sealed class AnswerHandler(HttpStatusCode? statusCode, string answer) : HttpMessageHandler
    {
        public string? Address { get; private set; }

        public string? Authorization { get; private set; }

        public string? IdempotencyKey { get; private set; }

        public string? Body { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Address = request.RequestUri!.ToString();
            Authorization = request.Headers.Authorization!.ToString();
            IdempotencyKey = request.Headers.GetValues("Idempotency-Key").Single();
            Body = await request.Content!.ReadAsStringAsync(cancellationToken);
            return statusCode is { } status
                ? new HttpResponseMessage(status) { Content = new StringContent(answer) }
                : throw new HttpRequestException("No connection");
        }
    }
}
