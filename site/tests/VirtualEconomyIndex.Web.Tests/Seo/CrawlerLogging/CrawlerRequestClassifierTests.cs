using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Seo.CrawlerLogging;

namespace VirtualEconomyIndex.Web.Tests.Seo.CrawlerLogging;

public sealed class CrawlerRequestClassifierTests
{
    [Fact]
    public void A_user_agent_containing_a_token_is_classified_by_its_crawler_name()
    {
        var classifier = CreateClassifier();

        Assert.Equal("Googlebot", classifier.Classify("Mozilla/5.0 (compatible; Googlebot/2.1; +http://www.google.com/bot.html)"));
    }

    [Fact]
    public void Matching_ignores_case()
    {
        var classifier = CreateClassifier();

        Assert.Equal("Bingbot", classifier.Classify("mozilla/5.0 (compatible; bingBOT/2.0)"));
    }

    [Fact]
    public void A_browser_user_agent_is_not_classified()
    {
        var classifier = CreateClassifier();

        Assert.Null(classifier.Classify("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 Chrome/120.0 Safari/537.36"));
    }

    [Fact]
    public void A_missing_or_empty_user_agent_is_not_classified()
    {
        var classifier = CreateClassifier();

        Assert.Null(classifier.Classify(null));
        Assert.Null(classifier.Classify(string.Empty));
    }

    [Fact]
    public void Claude_SearchBot_is_not_classified_as_ClaudeBot()
    {
        var classifier = CreateClassifier();

        Assert.Equal("Claude-SearchBot", classifier.Classify("Mozilla/5.0 AppleWebKit/537.36 (compatible; Claude-SearchBot/1.0; +https://www.anthropic.com)"));
        Assert.Equal("ClaudeBot", classifier.Classify("Mozilla/5.0 AppleWebKit/537.36 (compatible; ClaudeBot/1.0; +claudebot@anthropic.com)"));
    }

    [Fact]
    public void A_user_agent_matching_two_crawlers_gives_the_name_first_in_ordinal_order()
    {
        var classifier = new CrawlerRequestClassifier(Options.Create(new CrawlerRequestLogOptions
        {
            Crawlers = new Dictionary<string, string> { ["Zeta"] = "bot", ["Alpha"] = "bot" },
        }));

        Assert.Equal("Alpha", classifier.Classify("bot"));
    }

    private static CrawlerRequestClassifier CreateClassifier() =>
        new(Options.Create(new CrawlerRequestLogOptions
        {
            Crawlers = new Dictionary<string, string>
            {
                ["Bingbot"] = "Bingbot",
                ["ClaudeBot"] = "ClaudeBot",
                ["Claude-SearchBot"] = "Claude-SearchBot",
                ["Googlebot"] = "Googlebot",
            },
        }));
}
