using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Components.Formatting;

namespace VirtualEconomyIndex.Web.Tests.Components.Formatting;

public sealed class FreshnessLevelTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 16, 14, 5, 0, TimeSpan.Zero);

    private readonly DisplayFormatter formatter = DisplayFormatterFactory.Create();

    [Theory]
    [InlineData(0, FreshnessLevel.Fresh)]
    [InlineData(14 * 60 + 59, FreshnessLevel.Fresh)]
    [InlineData(15 * 60, FreshnessLevel.Ageing)]
    [InlineData(359 * 60 + 59, FreshnessLevel.Ageing)]
    [InlineData(360 * 60, FreshnessLevel.Stale)]
    [InlineData(5 * 86400, FreshnessLevel.Stale)]
    public void The_level_follows_the_default_thresholds(int ageInSeconds, FreshnessLevel expected)
    {
        Assert.Equal(expected, formatter.GetFreshnessLevel(Now.AddSeconds(-ageInSeconds), Now));
    }

    [Fact]
    public void An_observation_in_the_future_is_fresh()
    {
        Assert.Equal(FreshnessLevel.Fresh, formatter.GetFreshnessLevel(Now.AddMinutes(3), Now));
    }

    [Fact]
    public void Configured_thresholds_replace_the_defaults()
    {
        var custom = DisplayFormatterFactory.Create(new FreshnessOptions { AgeingAfterMinutes = 1, StaleAfterMinutes = 2 });

        Assert.Equal(FreshnessLevel.Ageing, custom.GetFreshnessLevel(Now.AddSeconds(-60), Now));
        Assert.Equal(FreshnessLevel.Stale, custom.GetFreshnessLevel(Now.AddSeconds(-120), Now));
    }

    [Theory]
    [InlineData(0, 360)]
    [InlineData(-1, 360)]
    [InlineData(15, 0)]
    [InlineData(15, 15)]
    [InlineData(15, 10)]
    public void Invalid_thresholds_stop_the_start(int ageingAfterMinutes, int staleAfterMinutes)
    {
        Assert.Throws<OptionsValidationException>(() => Resolve(new Dictionary<string, string?>
        {
            ["Freshness:AgeingAfterMinutes"] = ageingAfterMinutes.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["Freshness:StaleAfterMinutes"] = staleAfterMinutes.ToString(System.Globalization.CultureInfo.InvariantCulture),
        }));
    }

    [Fact]
    public void The_configuration_fragment_holds_the_defaults()
    {
        var path = Path.Combine(
            AppContext.BaseDirectory,
            "..", "..", "..", "..", "..", "src", "VirtualEconomyIndex.Web", "Configuration", "Web.Freshness.json");
        var configuration = new ConfigurationBuilder().AddJsonFile(Path.GetFullPath(path)).Build();

        Assert.Equal("15", configuration["Freshness:AgeingAfterMinutes"]);
        Assert.Equal("360", configuration["Freshness:StaleAfterMinutes"]);
        var options = Resolve(configuration.AsEnumerable().ToDictionary(pair => pair.Key, pair => pair.Value));
        Assert.Equal(15, options.AgeingAfterMinutes);
        Assert.Equal(360, options.StaleAfterMinutes);
    }

    private static FreshnessOptions Resolve(Dictionary<string, string?> values)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(values).Build();
        using var provider = new ServiceCollection().AddFormatting(configuration).BuildServiceProvider();
        return provider.GetRequiredService<IOptions<FreshnessOptions>>().Value;
    }
}
