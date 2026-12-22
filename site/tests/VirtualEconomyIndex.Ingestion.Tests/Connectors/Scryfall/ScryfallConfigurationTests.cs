using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.Connectors.Scryfall;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Tests.Connectors.Scryfall;

public sealed class ScryfallConfigurationTests
{
    private static IConfiguration LoadShippedFragments()
    {
        ConfigurationBuilder builder = new();
        foreach (string path in Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "Configuration"), "Ingestion.*.json").Order(StringComparer.Ordinal))
        {
            builder.AddJsonFile(path, optional: false);
        }

        return builder.Build();
    }

    [Fact]
    public void The_fragment_ships_switched_off_with_display_off_and_every_key()
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Ingestion.Scryfall.json"), optional: false)
            .Build();

        IConfigurationSection connector = configuration.GetSection("Connectors:Scryfall");
        Assert.False(bool.Parse(connector["Enabled"]!));
        Assert.False(bool.Parse(connector["DisplayEnabled"]!));
        Assert.True(bool.Parse(connector["IncludeInReferencePrice"]!));
        Assert.Equal("https://api.scryfall.com/", connector["BaseAddress"]);
        Assert.Equal("10800", connector["PollingIntervalSeconds"]);
        Assert.Equal("5", connector["StepSafetySeconds"]);
        Assert.Equal("32768", connector["DownloadChunkKilobytes"]);
        Assert.Equal("1024", connector["MaximumLineKilobytes"]);
        Assert.Equal("1", connector["RateLimit:TokenLimit"]);
        Assert.Equal("1", connector["RateLimit:TokensPerPeriod"]);
        Assert.Equal("1", connector["RateLimit:PeriodSeconds"]);
        Assert.Equal("https://scryfall.com/docs/api", connector["TermsUrl"]);
        Assert.Equal("2026-12-18", connector["TermsReviewedOnDate"]);
        Assert.Equal("Prices from Scryfall (TCGplayer market price, United States dollars)", connector["AttributionText"]);
        Assert.Equal("application/json", connector["ListingAcceptHeader"]);

        IConfigurationSection marketplace = configuration.GetSection("Marketplaces:Scryfall");
        Assert.Equal("Scryfall", marketplace["Name"]);
        Assert.Equal("scryfall", marketplace["Slug"]);
        Assert.Equal("https://scryfall.com/", marketplace["WebsiteUrl"]);
        Assert.Equal("PriceAggregator", marketplace["MarketplaceType"]);
        Assert.Equal("USD", marketplace["QuoteCurrencyCode"]);
        Assert.False(bool.Parse(marketplace["AffiliateEnabled"]!));
        Assert.False(marketplace.GetSection("Fees").Exists());

        Assert.True(bool.Parse(configuration["Jobs:ConnectorPollingJob:Scryfall:Enabled"]!));
        Assert.Equal("10800", configuration["Jobs:ConnectorPollingJob:Scryfall:IntervalSeconds"]);
    }

    [Fact]
    public void The_shipped_fragments_bind_and_validate_both_option_classes()
    {
        IConfiguration configuration = LoadShippedFragments();
        ServiceCollection services = new();
        services.AddLogging();
        services.AddScryfallConnector(configuration);
        using ServiceProvider provider = services.BuildServiceProvider();

        ConnectorOptions connector = provider.GetRequiredService<IOptionsMonitor<ConnectorOptions>>().Get("Scryfall");
        ScryfallConnectorOptions scryfall = provider.GetRequiredService<IOptions<ScryfallConnectorOptions>>().Value;

        Assert.False(connector.Enabled);
        Assert.False(connector.DisplayEnabled);
        Assert.Equal(5, scryfall.StepSafetySeconds);
        Assert.Equal(32768, scryfall.DownloadChunkKilobytes);
        Assert.Equal(1024, scryfall.MaximumLineKilobytes);
        Assert.Equal("default_cards", scryfall.BulkDataType);
    }

    [Fact]
    public async Task The_connector_resolves_from_the_connector_module_alone_without_a_host_environment()
    {
        // Built like ConnectorPollingFragmentTests: the connector module only, no IHostEnvironment and no snapshot module.
        IConfiguration configuration = LoadShippedFragments();
        ServiceCollection services = new();
        services.AddLogging();
        new ScryfallConnectorModule().Register(services, configuration, new HostingEnvironment { EnvironmentName = Environments.Production });
        await using ServiceProvider provider = services.BuildServiceProvider();

        IMarketplaceConnector connector = Assert.Single(provider.GetServices<IMarketplaceConnector>());

        Assert.IsType<ScryfallConnector>(connector);
        Assert.Equal("Scryfall", connector.ConnectorName);
        Assert.True(connector.Capabilities.ReturnsCompleteSnapshot);
        Assert.False(connector.Capabilities.RequiresItemList);
        Assert.Same(connector, provider.GetRequiredService<ScryfallConnector>());
        Assert.Null(provider.GetService<IHostEnvironment>());
    }

    [Fact]
    public void A_long_market_hash_name_is_cut_to_255_characters_without_splitting_a_surrogate_pair()
    {
        string name = new string('a', 254) + "\U0001F600" + "tail";

        string cut = ScryfallCardSelection.MarketHashNameFor(name, "m10", "146");

        Assert.Equal(254, cut.Length);
        Assert.Equal("Lightning Bolt (m10 146)", ScryfallCardSelection.MarketHashNameFor("Lightning Bolt", "m10", "146"));
        Assert.Equal(255, ScryfallCardSelection.MarketHashNameFor(new string('b', 300), "m10", "146").Length);
    }

    [Fact]
    public void The_stamp_is_the_update_time_in_coordinated_universal_time_without_colons()
    {
        Assert.Equal("20261220090945", ScryfallPreparationCursor.StampOf("2026-12-20T09:09:45.117+00:00"));
        Assert.Equal("20261220080945", ScryfallPreparationCursor.StampOf("2026-12-20T09:09:45.117+01:00"));
        Assert.Null(ScryfallPreparationCursor.TryParse("not a cursor"));
    }
}
