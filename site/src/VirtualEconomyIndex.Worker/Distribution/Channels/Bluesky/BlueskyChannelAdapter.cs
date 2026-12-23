using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Worker.Distribution.Dispatch;
using VirtualEconomyIndex.Worker.Distribution.PriceNews;

namespace VirtualEconomyIndex.Worker.Distribution.Channels.Bluesky;

/// <summary>
/// Signs in, uploads the picture and creates the post (AT Protocol). It signs in for every post: at most a few dozen a day,
/// where 300 are allowed, and no login has to be kept between two calls.
/// </summary>
public sealed class BlueskyChannelAdapter(IHttpClientFactory clients, IOptions<BlueskyChannelOptions> options, TimeProvider timeProvider) : IDistributionChannelAdapter
{
    public const string Name = "Bluesky";

    private const string PostCollection = "app.bsky.feed.post";

    public string ChannelName => Name;

    public bool IsConfigured => options.Value is { Handle.Length: > 0, ApplicationPassword.Length: > 0 };

    public async Task<ChannelSendResult> SendAsync(ChannelPost post, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(post);
        using var client = clients.CreateClient(DistributionDispatchServiceCollectionExtensions.HttpClientNameOf(Name));
        client.BaseAddress = options.Value.ServiceUrl;

        using var signIn = await client.PostAsJsonAsync(
            "xrpc/com.atproto.server.createSession",
            new { identifier = options.Value.Handle, password = options.Value.ApplicationPassword },
            cancellationToken).ConfigureAwait(false);
        if (!signIn.IsSuccessStatusCode)
        {
            return ChannelSendResult.Refused(Name, signIn.StatusCode);
        }

        var session = (await signIn.Content.ReadFromJsonAsync<Session>(cancellationToken).ConfigureAwait(false))!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);

        using var picture = new ByteArrayContent(post.ImagePng);
        picture.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        using var upload = await client.PostAsync(new Uri("xrpc/com.atproto.repo.uploadBlob", UriKind.Relative), picture, cancellationToken).ConfigureAwait(false);
        if (!upload.IsSuccessStatusCode)
        {
            return ChannelSendResult.Refused(Name, upload.StatusCode);
        }

        var uploaded = (await upload.Content.ReadFromJsonAsync<UploadedPicture>(cancellationToken).ConfigureAwait(false))!;
        using var create = await client.PostAsJsonAsync(
            "xrpc/com.atproto.repo.createRecord",
            new Dictionary<string, object> { ["repo"] = session.Identifier, ["collection"] = PostCollection, ["record"] = RecordOf(post, uploaded.Blob) },
            cancellationToken).ConfigureAwait(false);
        if (!create.IsSuccessStatusCode)
        {
            return ChannelSendResult.Refused(Name, create.StatusCode);
        }

        var created = await create.Content.ReadFromJsonAsync<CreatedRecord>(cancellationToken).ConfigureAwait(false);
        return ChannelSendResult.Sent(created?.Address);
    }

    private Dictionary<string, object> RecordOf(ChannelPost post, JsonElement blob)
    {
        var richText = BlueskyRichText.Create(post.Text, post.TargetUrl);
        return new Dictionary<string, object>
        {
            ["$type"] = PostCollection,
            ["text"] = richText.Text,
            ["createdAt"] = timeProvider.GetUtcNow().UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture),
            ["langs"] = new[] { "en" },
            ["facets"] = richText.Facets,
            ["embed"] = new Dictionary<string, object>
            {
                ["$type"] = "app.bsky.embed.images",
                ["images"] = new[]
                {
                    new { alt = post.AlternativeText, image = blob, aspectRatio = new { width = PriceCardSvg.Width, height = PriceCardSvg.Height } },
                },
            },
        };
    }

    private sealed record Session([property: JsonPropertyName("accessJwt")] string AccessToken, [property: JsonPropertyName("did")] string Identifier);

    private sealed record UploadedPicture([property: JsonPropertyName("blob")] JsonElement Blob);

    private sealed record CreatedRecord([property: JsonPropertyName("uri")] string? Address);
}
