using Microsoft.Extensions.Configuration;
using VirtualEconomyIndex.Web.Features.Validation.Counter;

namespace VirtualEconomyIndex.Web.Tests.Features.Validation.Counter;

public sealed class CrawlerUserAgentFilterTests
{
    private static CrawlerUserAgentFilter Create() => new(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
    {
        ["CrawlerLogs:Crawlers:Googlebot:UserAgentToken"] = "Googlebot",
        ["CrawlerLogs:Crawlers:Bingbot:UserAgentToken"] = "bingbot",
        ["CrawlerLogs:Crawlers:Other:VerificationMethod"] = "None",
    }).Build());

    [Theory]
    [InlineData("Mozilla/5.0 (compatible; Googlebot/2.1)", true)]
    [InlineData("Mozilla/5.0 (compatible; BingBot/2.0)", true)]
    [InlineData("Mozilla/5.0 (X11; Linux x86_64) Firefox/130.0", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Only_a_user_agent_containing_a_configured_token_is_a_crawler(string? userAgent, bool expected) =>
        Assert.Equal(expected, Create().IsCrawler(userAgent));

    [Fact]
    public void Without_configuration_nothing_is_a_crawler() =>
        Assert.False(new CrawlerUserAgentFilter(new ConfigurationBuilder().Build()).IsCrawler("Googlebot"));
}
