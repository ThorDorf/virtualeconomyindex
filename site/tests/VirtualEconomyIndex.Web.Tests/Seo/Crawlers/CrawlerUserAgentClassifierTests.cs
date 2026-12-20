using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Seo.Crawlers;

namespace VirtualEconomyIndex.Web.Tests.Seo.Crawlers;

public sealed class CrawlerUserAgentClassifierTests
{
    [Theory]
    [InlineData("Mozilla/5.0 (compatible; Googlebot/2.1; +http://www.google.com/bot.html)", "Googlebot")]
    [InlineData("Mozilla/5.0 (compatible; bingbot/2.0; +http://www.bing.com/bingbot.htm)", "Bingbot")]
    [InlineData("Mozilla/5.0 AppleWebKit/537.36 (KHTML, like Gecko; compatible; Claude-SearchBot/1.0; +Claude-SearchBot@anthropic.com)", "Claude-SearchBot")]
    [InlineData("Mozilla/5.0 AppleWebKit/537.36 (KHTML, like Gecko; compatible; ClaudeBot/1.0; +claudebot@anthropic.com)", "ClaudeBot")]
    [InlineData("Mozilla/5.0 AppleWebKit/537.36 (KHTML, like Gecko); compatible; ChatGPT-User/1.0; +https://openai.com/bot", "ChatGPT-User")]
    [InlineData("Mozilla/5.0 (compatible; PerplexityBot/1.0; +https://perplexity.ai/perplexitybot)", "PerplexityBot")]
    public void A_crawler_user_agent_is_named(string userAgent, string expected)
    {
        Assert.Equal(expected, CreateClassifierFromFragment().Classify(userAgent));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Mozilla/5.0 (Windows NT 10.0; Win64; x64) Chrome/120.0 Safari/537.36")]
    public void Anything_else_is_not_named(string? userAgent)
    {
        Assert.Null(CreateClassifierFromFragment().Classify(userAgent));
    }

    [Fact]
    public void Claude_SearchBot_is_not_classified_as_ClaudeBot()
    {
        var classifier = CreateClassifier(("ClaudeBot", "ClaudeBot"), ("Claude-SearchBot", "Claude-SearchBot"));

        Assert.Equal("Claude-SearchBot", classifier.Classify("compatible; Claude-SearchBot/1.0"));
    }

    [Fact]
    public void The_first_name_in_ordinal_order_wins_when_two_tokens_match()
    {
        var classifier = CreateClassifier(("Zeta", "bot"), ("Alpha", "crawler-bot"), ("alpha", "crawler"));

        Assert.Equal("Alpha", classifier.Classify("my CRAWLER-BOT/1.0"));
    }

    private static CrawlerUserAgentClassifier CreateClassifier(params (string Name, string Token)[] crawlers)
    {
        var options = new CrawlerListOptions();
        foreach (var (name, token) in crawlers)
        {
            options.Crawlers[name] = new CrawlerDefinitionOptions { UserAgentToken = token };
        }

        return new CrawlerUserAgentClassifier(Options.Create(options));
    }

    private static CrawlerUserAgentClassifier CreateClassifierFromFragment() =>
        new(Options.Create(CrawlerListFragment.Bind()));
}
