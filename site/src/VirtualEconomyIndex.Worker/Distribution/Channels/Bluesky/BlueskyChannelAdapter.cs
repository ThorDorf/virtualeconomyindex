using System.Buffers.Binary;
using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Worker.Distribution.Dispatch;

namespace VirtualEconomyIndex.Worker.Distribution.Channels.Bluesky;

/// <summary>
/// Signs in, uploads the picture and creates the post (AT Protocol). It signs in for every post: at most a few dozen a day,
/// where 300 are allowed, and no login has to be kept between two calls.
/// </summary>
public sealed class BlueskyChannelAdapter(IHttpClientFactory clients, IOptions<BlueskyChannelOptions> options, TimeProvider timeProvider) : IDistributionChannelAdapter
{
    public const string Name = "Bluesky";

    /// <summary>The limit of Bluesky.</summary>
    private const int MostHiddenHashtags = 8;

    private const string PostCollection = "app.bsky.feed.post";

    private static readonly string[] Languages = ["en"];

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
        using var create = await CreateAsync(client, session, RecordOf(post, uploaded.Blob), cancellationToken).ConfigureAwait(false);
        if (!create.IsSuccessStatusCode)
        {
            return ChannelSendResult.Refused(Name, create.StatusCode);
        }

        var created = await create.Content.ReadFromJsonAsync<CreatedRecord>(cancellationToken).ConfigureAwait(false);
        if (created is { Address: not null, ContentIdentifier: not null })
        {
            try
            {
                using var link = await CreateAsync(client, session, LinkRecordOf(post, uploaded.Blob, created), cancellationToken).ConfigureAwait(false);
            }
            catch (Exception exception) when (exception is HttpRequestException or OperationCanceledException)
            {
                // The post itself is out, and a second try would send it twice.
            }
        }

        return ChannelSendResult.Sent(created?.Address);
    }

    private static Task<HttpResponseMessage> CreateAsync(HttpClient client, Session session, Dictionary<string, object> record, CancellationToken cancellationToken) =>
        client.PostAsJsonAsync(
            "xrpc/com.atproto.repo.createRecord",
            new Dictionary<string, object> { ["repo"] = session.Identifier, ["collection"] = PostCollection, ["record"] = record },
            cancellationToken);

    /// <summary>The way to the page stands in our own reply: a link in every post reads as an advert.</summary>
    private Dictionary<string, object> LinkRecordOf(ChannelPost post, JsonElement blob, CreatedRecord parent) => new()
    {
        ["$type"] = PostCollection,
        ["text"] = string.Empty,
        ["createdAt"] = Now(),
        ["langs"] = Languages,
        ["reply"] = new { root = parent, parent },
        ["embed"] = new Dictionary<string, object>
        {
            ["$type"] = "app.bsky.embed.external",
            ["external"] = new { uri = post.TargetUrl, title = options.Value.LinkTitle, description = string.Empty, thumb = blob },
        },
    };

    private string Now() => timeProvider.GetUtcNow().UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture);

    private Dictionary<string, object> RecordOf(ChannelPost post, JsonElement blob)
    {
        var richText = BlueskyRichText.Create(post.Text);
        return new Dictionary<string, object>
        {
            ["$type"] = PostCollection,
            ["text"] = richText.Text,
            ["createdAt"] = Now(),
            ["langs"] = Languages,
            ["facets"] = richText.Facets,
            ["tags"] = BlueskyRichText.HashtagsOf(post.Text).SelectMany(match => options.Value.HiddenHashtags.GetValueOrDefault(match.Value[1..]) ?? []).Distinct().Take(MostHiddenHashtags),
            // A picture and no link card: it stands whole in the feed, and feeds that collect pictures take it.
            ["embed"] = new Dictionary<string, object>
            {
                ["$type"] = "app.bsky.embed.images",
                ["images"] = new[] { new { image = blob, alt = post.AlternativeText, aspectRatio = SizeOf(post.ImagePng) } },
            },
        };
    }

    /// <summary>A PNG names its width and height at a fixed place; without them the feed jumps while the picture loads.</summary>
    private static object SizeOf(byte[] png) => new
    {
        width = BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(16)),
        height = BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(20)),
    };

    private sealed record Session([property: JsonPropertyName("accessJwt")] string AccessToken, [property: JsonPropertyName("did")] string Identifier);

    private sealed record UploadedPicture([property: JsonPropertyName("blob")] JsonElement Blob);

    private sealed record CreatedRecord([property: JsonPropertyName("uri")] string? Address, [property: JsonPropertyName("cid")] string? ContentIdentifier);
}
