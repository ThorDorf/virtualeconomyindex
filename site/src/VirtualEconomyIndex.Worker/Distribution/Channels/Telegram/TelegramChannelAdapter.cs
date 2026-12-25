using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Worker.Distribution.Dispatch;

namespace VirtualEconomyIndex.Worker.Distribution.Channels.Telegram;

/// <summary>Sends the picture with the text and the link below it (Telegram Bot API, <c>sendPhoto</c>).</summary>
public sealed class TelegramChannelAdapter(IHttpClientFactory clients, IOptions<TelegramChannelOptions> options) : IDistributionChannelAdapter
{
    public const string Name = "Telegram";

    public string ChannelName => Name;

    public bool IsConfigured => options.Value is { BotToken.Length: > 0, ChannelIdentifier.Length: > 0 };

    public async Task<ChannelSendResult> SendAsync(ChannelPost post, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(post);
        using var form = new MultipartFormDataContent
        {
            { new StringContent(options.Value.ChannelIdentifier), "chat_id" },
            { new StringContent($"{WebUtility.HtmlEncode(string.Join("\n\n", new[] { post.Text, post.ReplyText }.Where(part => part.Length > 0)))}\n\n<a href=\"{WebUtility.HtmlEncode(post.TargetUrl)}\">{WebUtility.HtmlEncode(post.LinkTitle)}</a>"), "caption" },
            { new StringContent("HTML"), "parse_mode" },
            { new ByteArrayContent(post.ImagePng), "photo", "prices.png" },
        };
        using var client = clients.CreateClient(DistributionDispatchServiceCollectionExtensions.HttpClientNameOf(Name));
        using var response = await client.PostAsync(new Uri($"{options.Value.ServiceUrl}bot{options.Value.BotToken}/sendPhoto"), form, cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            return ChannelSendResult.Refused(Name, response.StatusCode);
        }

        var answer = await response.Content.ReadFromJsonAsync<Answer>(cancellationToken).ConfigureAwait(false);
        return ChannelSendResult.Sent(answer?.Result?.MessageIdentifier.ToString(CultureInfo.InvariantCulture));
    }

    private sealed record Answer([property: JsonPropertyName("result")] Message? Result);

    private sealed record Message([property: JsonPropertyName("message_id")] long MessageIdentifier);
}
