using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Worker.Distribution.Dispatch;

namespace VirtualEconomyIndex.Worker.Distribution.Channels.Discord;

/// <summary>Posts to our own Discord server through a webhook. A text can never mention anyone.</summary>
public sealed class DiscordChannelAdapter(IHttpClientFactory clients, IOptions<DiscordChannelOptions> options) : IDistributionChannelAdapter
{
    public const string Name = "Discord";

    public string ChannelName => Name;

    public bool IsConfigured => Uri.TryCreate(options.Value.WebhookUrl, UriKind.Absolute, out var address) && address.Scheme == Uri.UriSchemeHttps;

    public async Task<ChannelSendResult> SendAsync(ChannelPost post, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(post);

        // The angle brackets keep Discord from adding a second picture of the page.
        var payload = new Payload($"{string.Join('\n', new[] { post.Text, post.ReplyText }.Where(part => part.Length > 0))}\n[{post.LinkTitle}](<{post.TargetUrl}>)", new AllowedMentions([]), [new Attachment(0, post.AlternativeText)]);
        using var form = new MultipartFormDataContent
        {
            { JsonContent.Create(payload), "payload_json" },
            { new ByteArrayContent(post.ImagePng), "files[0]", "prices.png" },
        };
        using var client = clients.CreateClient(DistributionDispatchServiceCollectionExtensions.HttpClientNameOf(Name));
        using var response = await client.PostAsync(new Uri(options.Value.WebhookUrl + "?wait=true"), form, cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            return ChannelSendResult.Refused(Name, response.StatusCode);
        }

        var message = await response.Content.ReadFromJsonAsync<Message>(cancellationToken).ConfigureAwait(false);
        return ChannelSendResult.Sent(message?.Identifier);
    }

    private sealed record Payload(
        [property: JsonPropertyName("content")] string Content,
        [property: JsonPropertyName("allowed_mentions")] AllowedMentions AllowedMentions,
        [property: JsonPropertyName("attachments")] IReadOnlyList<Attachment> Attachments);

    private sealed record AllowedMentions([property: JsonPropertyName("parse")] IReadOnlyList<string> Parse);

    private sealed record Attachment([property: JsonPropertyName("id")] int Identifier, [property: JsonPropertyName("description")] string Description);

    private sealed record Message([property: JsonPropertyName("id")] string? Identifier);
}
