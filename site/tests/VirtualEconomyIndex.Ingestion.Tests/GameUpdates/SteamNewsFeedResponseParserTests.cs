using System.Text;
using VirtualEconomyIndex.Ingestion.GameUpdates;

namespace VirtualEconomyIndex.Ingestion.Tests.GameUpdates;

public sealed class SteamNewsFeedResponseParserTests
{
    private static readonly string[] OfficialFeedNames = ["steam_community_announcements"];

    [Fact]
    public async Task OfficialPostsOnlyAndMalformedItemsCountedAsSkipped()
    {
        await using FileStream stream = File.OpenRead(FixturePath());

        SteamNewsFeedParseResult result = await SteamNewsFeedResponseParser.ParseAsync(stream, OfficialFeedNames, CancellationToken.None);

        Assert.Equal(2, result.Posts.Count);
        Assert.All(result.Posts, post => Assert.Equal("steam_community_announcements", post.FeedName));
        Assert.Equal(2, result.SkippedCount);
    }

    [Fact]
    public async Task UnixSecondsBecomeCoordinatedUniversalTime()
    {
        await using FileStream stream = File.OpenRead(FixturePath());

        SteamNewsFeedParseResult result = await SteamNewsFeedResponseParser.ParseAsync(stream, OfficialFeedNames, CancellationToken.None);

        GameNewsPost post = Assert.Single(result.Posts, p => p.SourceKey == "1000000000000000001");
        Assert.Equal(new DateTime(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc), post.PublishedAtUtc);
        Assert.Equal(DateTimeKind.Utc, post.PublishedAtUtc.Kind);
    }

    [Fact]
    public async Task NumericIdentifierIsReadAsText()
    {
        string json = """{"appnews":{"newsitems":[{"gid":1234,"title":"T","url":"https://store.steampowered.com/n/1","date":1798804800,"feedname":"steam_community_announcements"}]}}""";

        SteamNewsFeedParseResult result = await ParseTextAsync(json);

        GameNewsPost post = Assert.Single(result.Posts);
        Assert.Equal("1234", post.SourceKey);
    }

    [Fact]
    public async Task DateOutsideTheRepresentableRangeIsSkipped()
    {
        string json = """{"appnews":{"newsitems":[{"gid":"1","title":"T","url":"https://store.steampowered.com/n/1","date":9223372036854775807,"feedname":"steam_community_announcements"}]}}""";

        SteamNewsFeedParseResult result = await ParseTextAsync(json);

        Assert.Empty(result.Posts);
        Assert.Equal(1, result.SkippedCount);
    }

    [Fact]
    public async Task NonWebLinkIsSkipped()
    {
        string json = """{"appnews":{"newsitems":[{"gid":"1","title":"T","url":"javascript:alert(1)","date":1798804800,"feedname":"steam_community_announcements"}]}}""";

        SteamNewsFeedParseResult result = await ParseTextAsync(json);

        Assert.Empty(result.Posts);
        Assert.Equal(1, result.SkippedCount);
    }

    [Fact]
    public async Task EmptyNewsListIsAnEmptyResult()
    {
        await using FileStream stream = File.OpenRead(EmptyFixturePath());

        SteamNewsFeedParseResult result = await SteamNewsFeedResponseParser.ParseAsync(stream, OfficialFeedNames, CancellationToken.None);

        Assert.Empty(result.Posts);
        Assert.Equal(0, result.SkippedCount);
    }

    [Fact]
    public async Task ResponseWithoutNewsItemsThrows()
    {
        await Assert.ThrowsAsync<InvalidDataException>(() => ParseTextAsync("""{"appnews":{"appid":730}}"""));
    }

    private static async Task<SteamNewsFeedParseResult> ParseTextAsync(string json)
    {
        using MemoryStream stream = new(Encoding.UTF8.GetBytes(json));
        return await SteamNewsFeedResponseParser.ParseAsync(stream, OfficialFeedNames, CancellationToken.None);
    }

    private static string FixturePath() => Path.Combine(AppContext.BaseDirectory, "GameUpdates", "Fixtures", "getnewsforapp-documentation-example.json");

    private static string EmptyFixturePath() => Path.Combine(AppContext.BaseDirectory, "GameUpdates", "Fixtures", "getnewsforapp-empty-documentation-example.json");
}
