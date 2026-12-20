using System.Text.Json.Nodes;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Web.Seo.CrawlerHits;
using VirtualEconomyIndex.Web.Seo.Crawlers;
using VirtualEconomyIndex.Web.Seo.Pipeline;
using VirtualEconomyIndex.Web.Tests.Seo.Crawlers;

namespace VirtualEconomyIndex.Web.Tests.Seo.CrawlerHits;

public sealed class CrawlerHitsRegistrationTests
{
    [Fact]
    public void The_fragment_holds_the_defaults_of_architecture_section_8()
    {
        var recorder = JsonNode.Parse(File.ReadAllText(CrawlerFragments.Path("Web.SeoCrawlerHits.json")))!["CrawlerLogs"]!["Recorder"]!;
        var defaults = new CrawlerHitRecorderOptions();

        Assert.True((bool)recorder["Enabled"]!);
        Assert.Equal(60, (int)recorder["FlushIntervalSeconds"]!);
        Assert.Equal(5, (int)recorder["ShutdownFlushSeconds"]!);
        Assert.Equal(10000, (int)recorder["QueueCapacity"]!);
        Assert.Equal(5000, (int)recorder["MaximumPathsPerFlush"]!);
        Assert.Equal(1440, (int)recorder["VerificationCacheMinutes"]!);
        Assert.Equal(10000, (int)recorder["MaximumCachedAddresses"]!);
        Assert.Equal(24, (int)recorder["AddressRangesRefreshHours"]!);
        Assert.Equal(30, (int)recorder["AddressRangesDownloadTimeoutSeconds"]!);
        Assert.Equal(5, (int)recorder["DnsTimeoutSeconds"]!);
        Assert.Equal(defaults.FlushIntervalSeconds, (int)recorder["FlushIntervalSeconds"]!);
    }

    [Fact]
    public void The_fragments_register_the_recorder_at_order_55_and_it_resolves()
    {
        using var provider = BuildProvider(new Dictionary<string, string?>());

        var registration = Assert.Single(provider.GetServices<ISeoMiddlewareRegistration>());
        Assert.Equal(CrawlerHitRecorderMiddlewareRegistration.PipelineOrder, registration.Order);
        Assert.NotNull(provider.GetRequiredService<CrawlerHitFlusher>());
        Assert.NotNull(provider.GetRequiredService<ICrawlerVerifier>());
        Assert.NotNull(provider.GetRequiredService<IOptions<CrawlerHitRecorderOptions>>().Value);
        Assert.Equal(13, provider.GetRequiredService<IOptions<CrawlerListOptions>>().Value.Crawlers.Count);
    }

    [Fact]
    public void The_download_client_sends_the_configured_user_agent_and_timeout()
    {
        using var provider = BuildProvider(new Dictionary<string, string?>
        {
            ["Ingestion:UserAgent"] = "VirtualEconomyIndexBot/1.0 (+https://virtualeconomyindex.com/)",
        });

        using var client = provider.GetRequiredService<IHttpClientFactory>().CreateClient(AddressRangeCrawlerVerification.HttpClientName);

        Assert.Equal("VirtualEconomyIndexBot/1.0 (+https://virtualeconomyindex.com/)", client.DefaultRequestHeaders.UserAgent.ToString());
        Assert.Equal(TimeSpan.FromSeconds(30), client.Timeout);
    }

    [Fact]
    public void A_disabled_recorder_registers_nothing()
    {
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddJsonFile(CrawlerFragments.Path("Web.SeoCrawlers.json"))
            .AddJsonFile(CrawlerFragments.Path("Web.SeoCrawlerHits.json"))
            .AddInMemoryCollection(new Dictionary<string, string?> { ["CrawlerLogs:Recorder:Enabled"] = "false" })
            .Build();

        services.AddSeoCrawlerHits(configuration);

        Assert.Empty(services);
    }

    [Fact]
    public async Task A_disabled_recorder_records_nothing_through_the_pipeline_registrations()
    {
        using var provider = BuildProvider(new Dictionary<string, string?> { ["CrawlerLogs:Recorder:Enabled"] = "false" });

        Assert.Empty(provider.GetServices<ISeoMiddlewareRegistration>());
        Assert.Null(provider.GetService<CrawlerHitQueue>());
        await Task.CompletedTask;
    }

    [Fact]
    public void An_invalid_number_fails_validation()
    {
        using var provider = BuildProvider(new Dictionary<string, string?> { ["CrawlerLogs:Recorder:QueueCapacity"] = "0" });

        Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IOptions<CrawlerHitRecorderOptions>>().Value);
    }

    private static ServiceProvider BuildProvider(Dictionary<string, string?> overrides)
    {
        var configuration = new ConfigurationBuilder()
            .AddJsonFile(CrawlerFragments.Path("Web.SeoCrawlers.json"))
            .AddJsonFile(CrawlerFragments.Path("Web.SeoCrawlerHits.json"))
            .AddInMemoryCollection(overrides)
            .Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<ICrawlerHitWriter>(new FakeCrawlerHitWriter());
        services.AddSingleton<IHostApplicationLifetime>(new FakeHostApplicationLifetime());
        services.AddSeoCrawlerHits(configuration);
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }
}
