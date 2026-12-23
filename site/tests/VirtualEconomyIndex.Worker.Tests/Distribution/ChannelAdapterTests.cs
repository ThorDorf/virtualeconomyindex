using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Worker.Distribution.Channels.Bluesky;
using VirtualEconomyIndex.Worker.Distribution.Channels.Discord;
using VirtualEconomyIndex.Worker.Distribution.Channels.Telegram;
using VirtualEconomyIndex.Worker.Distribution.Channels.X;
using VirtualEconomyIndex.Worker.Distribution.Dispatch;

namespace VirtualEconomyIndex.Worker.Tests.Distribution;

public sealed class ChannelAdapterTests : IDisposable
{
    private static readonly ChannelPost Post = new("▲ Séance +5% @everyone #MTG", "https://virtualeconomyindex.com/mtg/movers/gainers/?utm_source=x", [1, 2, 3], "Séance rose");

    private readonly RecordingHandler handler = new();
    private readonly FakeTimeProvider clock = new(DateTimeOffset.FromUnixTimeSeconds(1798032000));

    public void Dispose() => handler.Dispose();

    [Fact]
    public async Task BlueskyCountsLinksAndHashtagsInBytes()
    {
        handler.Answer("""{"accessJwt":"jwt","did":"did:plc:1"}""").Answer("""{"blob":{"$type":"blob","size":3}}""").Answer("""{"uri":"at://1"}""");
        var adapter = new BlueskyChannelAdapter(handler, Options.Create(new BlueskyChannelOptions { Handle = "vei.bsky.social", ApplicationPassword = "secret" }), clock);

        var result = await adapter.SendAsync(Post, CancellationToken.None);

        Assert.Equal("at://1", result.PlatformPostIdentifier);
        Assert.Equal("Bearer jwt", handler.Requests[2].Request.Headers.Authorization!.ToString());
        using var body = JsonDocument.Parse(handler.Requests[2].Body);
        var record = body.RootElement.GetProperty("record");
        var text = Encoding.UTF8.GetBytes(record.GetProperty("text").GetString()!);
        var facets = record.GetProperty("facets").EnumerateArray().ToList();
        Assert.Equal(["#MTG", "virtualeconomyindex.com/mtg/movers/gainers"], facets.Select(facet => Encoding.UTF8.GetString(
            text[facet.GetProperty("index").GetProperty("byteStart").GetInt32()..facet.GetProperty("index").GetProperty("byteEnd").GetInt32()])));
        Assert.Equal(Post.TargetUrl, facets[1].GetProperty("features")[0].GetProperty("uri").GetString());
        var image = record.GetProperty("embed").GetProperty("images")[0];
        Assert.Equal("Séance rose", image.GetProperty("alt").GetString());
        Assert.Equal(3, image.GetProperty("image").GetProperty("size").GetInt32());
    }

    [Fact]
    public async Task ARefusedLoginIsNotTriedAgainAndTheErrorHoldsNoPassword()
    {
        handler.Answer("{}", HttpStatusCode.Unauthorized);
        var adapter = new BlueskyChannelAdapter(handler, Options.Create(new BlueskyChannelOptions { Handle = "vei", ApplicationPassword = "secret" }), clock);

        Assert.Equal(new ChannelSendResult(null, "Bluesky answered 401", false), await adapter.SendAsync(Post, CancellationToken.None));
    }

    [Fact]
    public async Task TelegramGetsThePictureWithTheTextAndTheLink()
    {
        handler.Answer("""{"ok":true,"result":{"message_id":42}}""");
        var adapter = new TelegramChannelAdapter(handler, Options.Create(new TelegramChannelOptions { BotToken = "1:abc", ChannelIdentifier = "@vei" }));

        Assert.Equal("42", (await adapter.SendAsync(Post, CancellationToken.None)).PlatformPostIdentifier);

        Assert.Equal("https://api.telegram.org/bot1:abc/sendPhoto", handler.Requests[0].Request.RequestUri!.AbsoluteUri);
        Assert.Contains(Post.TargetUrl, handler.Requests[0].Body, StringComparison.Ordinal);
        Assert.Contains("name=photo", handler.Requests[0].Body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TooManyRequestsIsTheOnlyAnswerThatIsTriedAgain()
    {
        handler.Answer("{}", HttpStatusCode.TooManyRequests).Answer("{}", HttpStatusCode.BadGateway);
        var adapter = new TelegramChannelAdapter(handler, Options.Create(new TelegramChannelOptions { BotToken = "1:abc", ChannelIdentifier = "@vei" }));

        Assert.True((await adapter.SendAsync(Post, CancellationToken.None)).CanRetry);
        Assert.False((await adapter.SendAsync(Post, CancellationToken.None)).CanRetry);
    }

    [Fact]
    public async Task DiscordCanNeverMentionAnyone()
    {
        handler.Answer("""{"id":"7"}""");
        var adapter = new DiscordChannelAdapter(handler, Options.Create(new DiscordChannelOptions { WebhookUrl = "https://discord.com/api/webhooks/1/token" }));

        Assert.Equal("7", (await adapter.SendAsync(Post, CancellationToken.None)).PlatformPostIdentifier);

        Assert.Contains("\"allowed_mentions\":{\"parse\":[]}", handler.Requests[0].Body, StringComparison.Ordinal);
        Assert.EndsWith("?wait=true", handler.Requests[0].Request.RequestUri!.AbsoluteUri, StringComparison.Ordinal);
    }

    [Fact]
    public async Task XGetsNoLinkBecauseALinkCostsThirteenTimesAsMuch()
    {
        handler.Answer("""{"data":{"id":"9"}}""").Answer("{}").Answer("""{"data":{"id":"10"}}""");
        var adapter = new XChannelAdapter(handler, Options.Create(Keys()), clock);

        Assert.Equal("10", (await adapter.SendAsync(Post, CancellationToken.None)).PlatformPostIdentifier);

        Assert.Equal("https://api.x.com/2/tweets", handler.Requests[2].Request.RequestUri!.AbsoluteUri);
        Assert.Contains("\"media_ids\":[\"9\"]", handler.Requests[2].Body, StringComparison.Ordinal);
        Assert.DoesNotContain("virtualeconomyindex.com", handler.Requests[2].Body, StringComparison.Ordinal);
    }

    /// <summary>The expected value was calculated separately with the hmac module of Python.</summary>
    [Fact]
    public void TheSignatureOfXIsRight()
    {
        var header = OAuthRequestSigner.CreateHeader(HttpMethod.Post, new Uri("https://api.x.com/2/tweets"), Keys(), "nonce", clock.GetUtcNow());

        Assert.Contains($"oauth_signature=\"{Uri.EscapeDataString("yfCEaVnKk3gVfSY8oxNi3Fzt4Gs=")}\"", header, StringComparison.Ordinal);
    }

    [Fact]
    public void WithoutALoginNoChannelIsConfigured()
    {
        Assert.False(new BlueskyChannelAdapter(handler, Options.Create(new BlueskyChannelOptions()), clock).IsConfigured);
        Assert.False(new TelegramChannelAdapter(handler, Options.Create(new TelegramChannelOptions())).IsConfigured);
        Assert.False(new DiscordChannelAdapter(handler, Options.Create(new DiscordChannelOptions())).IsConfigured);
        Assert.False(new XChannelAdapter(handler, Options.Create(new XChannelOptions()), clock).IsConfigured);
    }

    private static XChannelOptions Keys() => new() { ConsumerKey = "consumer", ConsumerSecret = "consumer secret", AccessToken = "token", AccessTokenSecret = "token/secret" };
}
