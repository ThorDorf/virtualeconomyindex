using System.Text.Json.Nodes;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Seo.Crawlers;

namespace VirtualEconomyIndex.Web.Tests.Seo.Crawlers;

public sealed class CrawlerListOptionsTests
{
    private static readonly string[] SearchEngineCrawlers = ["Googlebot", "Bingbot"];

    [Fact]
    public void The_fragment_lists_Googlebot_Bingbot_and_the_robots_crawlers_13_in_all_each_with_its_name_as_token()
    {
        var fragmentNames = JsonNode.Parse(File.ReadAllText(CrawlerFragments.Path("Web.SeoCrawlers.json")))!["CrawlerLogs"]!["Crawlers"]!
            .AsObject()
            .Select(pair => pair.Key)
            .Order(StringComparer.Ordinal)
            .ToList();
        var robots = JsonNode.Parse(File.ReadAllText(CrawlerFragments.Path("Web.SeoRobots.json")))!["Robots"]!;
        var expectedNames = SearchEngineCrawlers
            .Concat(robots["RetrievalCrawlers"]!.AsArray().Select(name => name!.GetValue<string>()))
            .Concat(robots["TrainingCrawlers"]!.AsArray().Select(name => name!.GetValue<string>()))
            .Order(StringComparer.Ordinal)
            .ToList();
        var options = CrawlerListFragment.Bind();

        Assert.Equal(13, options.Crawlers.Count);
        Assert.Equal(expectedNames, fragmentNames);
        Assert.Equal(fragmentNames, options.Crawlers.Keys.Order(StringComparer.Ordinal));
        Assert.All(options.Crawlers, crawler => Assert.Equal(crawler.Key, crawler.Value.UserAgentToken));
    }

    [Fact]
    public void The_fragment_passes_validation()
    {
        Assert.True(new CrawlerListOptionsValidator().Validate(null, CrawlerListFragment.Bind()).Succeeded);
    }

    [Fact]
    public void The_fragment_holds_the_verified_methods()
    {
        var crawlers = CrawlerListFragment.Bind().Crawlers;

        Assert.Equal(CrawlerVerificationMethod.ReverseDns, crawlers["Googlebot"].VerificationMethod);
        Assert.Equal([".googlebot.com", ".google.com"], crawlers["Googlebot"].HostNameSuffixes);
        Assert.Equal(CrawlerVerificationMethod.ReverseDns, crawlers["Bingbot"].VerificationMethod);
        Assert.Equal([".search.msn.com"], crawlers["Bingbot"].HostNameSuffixes);
        Assert.Equal("https://openai.com/gptbot.json", crawlers["GPTBot"].AddressRangesUrl);
        Assert.Equal("https://openai.com/searchbot.json", crawlers["OAI-SearchBot"].AddressRangesUrl);
        Assert.Equal("https://openai.com/chatgpt-user.json", crawlers["ChatGPT-User"].AddressRangesUrl);
        Assert.Equal("https://www.perplexity.ai/perplexitybot.json", crawlers["PerplexityBot"].AddressRangesUrl);
        Assert.Equal("https://www.perplexity.ai/perplexity-user.json", crawlers["Perplexity-User"].AddressRangesUrl);
        Assert.All(
            crawlers.Where(crawler => crawler.Value.VerificationMethod == CrawlerVerificationMethod.AddressRanges),
            crawler => Assert.StartsWith("https://", crawler.Value.AddressRangesUrl, StringComparison.Ordinal));
    }

    [Fact]
    public void Reverse_dns_without_a_suffix_fails()
    {
        var options = new CrawlerListOptions();
        options.Crawlers["Googlebot"] = new CrawlerDefinitionOptions { UserAgentToken = "Googlebot", VerificationMethod = CrawlerVerificationMethod.ReverseDns };

        var result = new CrawlerListOptionsValidator().Validate(null, options);

        Assert.True(result.Failed);
        Assert.Contains("HostNameSuffixes", result.FailureMessage, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("openai.com/gptbot.json")]
    [InlineData("http://openai.com/gptbot.json")]
    public void Address_ranges_without_an_absolute_https_url_fail(string? url)
    {
        var options = new CrawlerListOptions();
        options.Crawlers["GPTBot"] = new CrawlerDefinitionOptions { UserAgentToken = "GPTBot", VerificationMethod = CrawlerVerificationMethod.AddressRanges, AddressRangesUrl = url };

        Assert.True(new CrawlerListOptionsValidator().Validate(null, options).Failed);
    }

    [Fact]
    public void A_crawler_without_a_token_fails()
    {
        var options = new CrawlerListOptions();
        options.Crawlers["Googlebot"] = new CrawlerDefinitionOptions { UserAgentToken = string.Empty };

        Assert.True(new CrawlerListOptionsValidator().Validate(null, options).Failed);
    }

    [Fact]
    public void An_empty_list_fails_on_start()
    {
        var configuration = new ConfigurationBuilder().Build();
        var services = new ServiceCollection();
        services.AddSeoCrawlers(configuration);
        using var provider = services.BuildServiceProvider();

        Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IOptions<CrawlerListOptions>>().Value);
    }

    [Fact]
    public void Adding_the_crawler_list_twice_is_harmless()
    {
        var configuration = CrawlerListFragment.Load();
        var services = new ServiceCollection();

        services.AddSeoCrawlers(configuration);
        var count = services.Count;
        services.AddSeoCrawlers(configuration);
        using var provider = services.BuildServiceProvider();

        Assert.Equal(count, services.Count);
        Assert.Single(provider.GetServices<CrawlerUserAgentClassifier>());
        Assert.Equal("Googlebot", provider.GetRequiredService<CrawlerUserAgentClassifier>().Classify("Googlebot/2.1"));
    }
}
