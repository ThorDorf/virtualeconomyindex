using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Data.Queries;

public sealed class QueryConfigurationTests
{
    [Fact]
    public void FragmentsParseAndFreePlanAllowsFiftyAlerts()
    {
        var configuration = QueryConfigurationFiles.Build();

        Assert.Equal(50, configuration.GetValue<int>("Plans:Free:MaximumAlerts"));
        Assert.Null(configuration.GetValue<int?>("Plans:Plus:MaximumPortfolios"));
        Assert.Equal("Metered199", configuration["Plans:Metered199:ApiTierName"]);
        Assert.Equal("true", configuration["Plans:Pro:CanUseWebhooks"], ignoreCase: true);
        Assert.Equal(5, configuration.GetValue<int>("LinkGraph:MinimumInboundLinks"));
        Assert.Equal(1.00m, configuration.GetValue<decimal>("Movers:MinimumPrice"));
    }

    [Theory]
    [InlineData("Home", 60)]
    [InlineData("GameHub", 120)]
    [InlineData("ItemList", 300)]
    [InlineData("ItemPage", 600)]
    [InlineData("Marketplace", 600)]
    [InlineData("Index", 300)]
    [InlineData("Tool", 300)]
    [InlineData("Editorial", 3600)]
    [InlineData("Sitemap", 3600)]
    [InlineData("ShareCard", 86400)]
    public void EveryPolicyHasItsDuration(string policyName, int seconds)
    {
        var configuration = QueryConfigurationFiles.Build();

        Assert.Equal(seconds, configuration.GetValue<int>($"Caching:Policies:{policyName}:DurationSeconds"));
    }

    [Fact]
    public void PolicyNameConstantsMatchTheConfiguredPolicies()
    {
        var configuration = QueryConfigurationFiles.Build();
        var constants = typeof(QueryCachePolicyNames).GetFields().Select(field => (string)field.GetRawConstantValue()!).Order().ToArray();
        var configured = configuration.GetSection("Caching:Policies").GetChildren().Select(section => section.Key).Order().ToArray();

        Assert.Equal(configured, constants);
    }

    [Fact]
    public void TheCacheTakesALargeResultFromTheConfiguration()
    {
        using var provider = new ServiceCollection()
            .AddQueryInfrastructure(QueryConfigurationFiles.Build())
            .BuildServiceProvider();

        Assert.Equal(8L * 1024 * 1024, provider.GetRequiredService<IOptions<HybridCacheOptions>>().Value.MaximumPayloadBytes);
    }

    [Fact]
    public void FreshnessOptionsBindAndBuildTheRule()
    {
        using var provider = new ServiceCollection()
            .AddQueryInfrastructure(QueryConfigurationFiles.Build())
            .BuildServiceProvider();

        var options = provider.GetRequiredService<IOptions<FreshnessOptions>>().Value;
        var rule = options.ToRule();

        Assert.Equal(15, options.AgeingAfterMinutes);
        Assert.Equal(TimeSpan.FromMinutes(360), rule.CurrentMaximumAge);
        Assert.Equal(TimeSpan.FromMinutes(4320), rule.ExpiredAge);
        Assert.Equal(PriceFreshness.Stale, rule.Classify(new DateTime(2027, 1, 1, 6, 0, 0, DateTimeKind.Utc), new DateTime(2027, 1, 1, 12, 0, 1, DateTimeKind.Utc)));
    }

    [Theory]
    [InlineData(360, 15, 4320)]
    [InlineData(15, 15, 4320)]
    [InlineData(15, 360, 360)]
    public void FreshnessLimitsThatAreNotAscendingAreRejected(int ageing, int stale, int expired)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Freshness:AgeingAfterMinutes"] = ageing.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["Freshness:StaleAfterMinutes"] = stale.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["Freshness:ExpiredAfterMinutes"] = expired.ToString(System.Globalization.CultureInfo.InvariantCulture),
        }).Build();
        using var provider = new ServiceCollection().AddQueryInfrastructure(configuration).BuildServiceProvider();

        Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IOptions<FreshnessOptions>>().Value);
    }
}
