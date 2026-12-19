using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Features.Affiliates.Redirect;

namespace VirtualEconomyIndex.Web.Tests.Features.Affiliates.Redirect;

public sealed class CrawlerUserAgentDetectorTests
{
    [Theory]
    [InlineData("Mozilla/5.0 (compatible; Googlebot/2.1; +http://www.google.com/bot.html)", true)]
    [InlineData("Mozilla/5.0 (compatible; YandexBot/3.0)", true)]
    [InlineData("Mozilla/5.0 AppleWebKit/537.36 (KHTML, like Gecko; compatible; Bytespider; spider-feedback@bytedance.com)", true)]
    [InlineData("Some-Crawler/1.0", true)]
    [InlineData("Slack Link Preview", true)]
    [InlineData("UptimeMonitor/2.0", true)]
    [InlineData("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Matches_the_default_tokens_without_regard_to_case(string? userAgent, bool expected)
    {
        Assert.Equal(expected, CreateDetectorFromFragment().IsCrawler(userAgent));
    }

    [Fact]
    public void Tokens_come_from_configuration()
    {
        var detector = new CrawlerUserAgentDetector(Options.Create(new AffiliateRedirectOptions { CrawlerUserAgentTokens = ["sample-agent"] }));

        Assert.True(detector.IsCrawler("Sample-Agent/1.0"));
        Assert.False(detector.IsCrawler("Googlebot/2.1"));
    }

    private static CrawlerUserAgentDetector CreateDetectorFromFragment()
    {
        var configuration = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Web.AffiliateRedirect.json"), optional: false)
            .Build();
        var options = new AffiliateRedirectOptions();
        configuration.GetSection(AffiliateRedirectOptions.SectionName).Bind(options);
        return new CrawlerUserAgentDetector(Options.Create(options));
    }
}
