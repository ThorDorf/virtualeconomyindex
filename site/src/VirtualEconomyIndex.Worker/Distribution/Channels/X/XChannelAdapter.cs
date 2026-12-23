using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Worker.Distribution.Dispatch;

namespace VirtualEconomyIndex.Worker.Distribution.Channels.X;

/// <summary>
/// Posts the picture with the text and without the link: a post with a link costs 0.20 dollars and one without 0.015
/// (read 2026-12-23). The picture shows the address of the site.
/// </summary>
public sealed class XChannelAdapter(IHttpClientFactory clients, IOptions<XChannelOptions> options, TimeProvider timeProvider) : IDistributionChannelAdapter
{
    public const string Name = "X";

    public string ChannelName => Name;

    public bool IsConfigured => options.Value is { ConsumerKey.Length: > 0, ConsumerSecret.Length: > 0, AccessToken.Length: > 0, AccessTokenSecret.Length: > 0 };

    public async Task<ChannelSendResult> SendAsync(ChannelPost post, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(post);
        using var client = clients.CreateClient(DistributionDispatchServiceCollectionExtensions.HttpClientNameOf(Name));

        using var form = new MultipartFormDataContent
        {
            { new ByteArrayContent(post.ImagePng), "media", "prices.png" },
            { new StringContent("tweet_image"), "media_category" },
        };
        using var upload = await SendSignedAsync(client, "2/media/upload", form, cancellationToken).ConfigureAwait(false);
        if (!upload.IsSuccessStatusCode)
        {
            return ChannelSendResult.Refused(Name, upload.StatusCode);
        }

        var picture = (await upload.Content.ReadFromJsonAsync<Answer>(cancellationToken).ConfigureAwait(false))!.Data.Identifier;

        // A picture without its description is still worth posting, so the answer is not checked.
        using var description = JsonContent.Create(new { id = picture, metadata = new { alt_text = new { text = post.AlternativeText } } });
        using var described = await SendSignedAsync(client, "2/media/metadata", description, cancellationToken).ConfigureAwait(false);

        using var body = JsonContent.Create(new { text = post.Text, media = new { media_ids = new[] { picture } } });
        using var create = await SendSignedAsync(client, "2/tweets", body, cancellationToken).ConfigureAwait(false);
        return create.IsSuccessStatusCode
            ? ChannelSendResult.Sent((await create.Content.ReadFromJsonAsync<Answer>(cancellationToken).ConfigureAwait(false))!.Data.Identifier)
            : ChannelSendResult.Refused(Name, create.StatusCode);
    }

    private async Task<HttpResponseMessage> SendSignedAsync(HttpClient client, string path, HttpContent content, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(options.Value.ServiceUrl, path)) { Content = content };
        request.Headers.Add("Authorization", OAuthRequestSigner.CreateHeader(request.Method, request.RequestUri!, options.Value, Guid.NewGuid().ToString("N"), timeProvider.GetUtcNow()));
        return await client.SendAsync(request, cancellationToken).ConfigureAwait(false);
    }

    private sealed record Answer([property: JsonPropertyName("data")] AnswerData Data);

    private sealed record AnswerData([property: JsonPropertyName("id")] string Identifier);
}
