using Microsoft.Extensions.Configuration;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Worker.Jobs.MarketplaceConfigurationSyncJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.MarketplaceConfigurationSyncJob;

/// <summary>ING-015: the checks that need no database.</summary>
public sealed class MarketplaceConfigurationReaderTests
{
    private static IConfiguration Build(Dictionary<string, string?> values) => new ConfigurationBuilder().AddInMemoryCollection(values).Build();

    private static Dictionary<string, string?> ValidMarketplace(string name = "Skinport", string slug = "skinport") => new()
    {
        [$"Marketplaces:{name}:Name"] = name,
        [$"Marketplaces:{name}:Slug"] = slug,
        [$"Marketplaces:{name}:WebsiteUrl"] = "https://example.test",
        [$"Marketplaces:{name}:MarketplaceType"] = "PeerToPeer",
        [$"Connectors:{name}:Enabled"] = "true",
    };

    [Fact]
    public void AValidSectionIsReadWithDefaults()
    {
        var definition = Assert.Single(MarketplaceConfigurationReader.ReadMarketplaces(Build(ValidMarketplace())));

        Assert.Equal("Skinport", definition.ConnectorName);
        Assert.Equal("USD", definition.QuoteCurrencyCode);
        Assert.True(definition.IsEnabled);
        Assert.True(definition.IsDisplayed);
        Assert.True(definition.IncludesInReferencePrice);
        Assert.Equal(MarketplaceType.PeerToPeer, definition.MarketplaceType);
    }

    [Fact]
    public void TheSwitchesComeFromTheConnectorsSection()
    {
        var values = ValidMarketplace();
        values["Connectors:Skinport:DisplayEnabled"] = "false";
        values["Connectors:Skinport:IncludeInReferencePrice"] = "false";

        var definition = Assert.Single(MarketplaceConfigurationReader.ReadMarketplaces(Build(values)));

        Assert.False(definition.IsDisplayed);
        Assert.False(definition.IncludesInReferencePrice);
    }

    [Fact]
    public void AMissingConnectorsSectionIsAnError()
    {
        var values = ValidMarketplace();
        values.Remove("Connectors:Skinport:Enabled");

        var exception = Assert.Throws<MarketplaceConfigurationException>(() => MarketplaceConfigurationReader.ReadMarketplaces(Build(values)));

        Assert.Equal("Marketplaces:Skinport", exception.ConfigurationKey);
    }

    [Fact]
    public void AnUnknownMarketplaceTypeIsAnError()
    {
        var values = ValidMarketplace();
        values["Marketplaces:Skinport:MarketplaceType"] = "Bazaar";

        var exception = Assert.Throws<MarketplaceConfigurationException>(() => MarketplaceConfigurationReader.ReadMarketplaces(Build(values)));

        Assert.Equal("Marketplaces:Skinport:MarketplaceType", exception.ConfigurationKey);
    }

    [Fact]
    public void ADuplicateSlugIsAnError()
    {
        var values = ValidMarketplace();
        foreach (var pair in ValidMarketplace("Waxpeer", "skinport"))
        {
            values[pair.Key] = pair.Value;
        }

        var exception = Assert.Throws<MarketplaceConfigurationException>(() => MarketplaceConfigurationReader.ReadMarketplaces(Build(values)));

        Assert.Equal("Marketplaces:Waxpeer:Slug", exception.ConfigurationKey);
    }

    [Theory]
    [InlineData("Name")]
    [InlineData("Slug")]
    [InlineData("WebsiteUrl")]
    [InlineData("MarketplaceType")]
    public void AMissingRequiredValueIsAnError(string valueName)
    {
        var values = ValidMarketplace();
        values.Remove($"Marketplaces:Skinport:{valueName}");

        var exception = Assert.Throws<MarketplaceConfigurationException>(() => MarketplaceConfigurationReader.ReadMarketplaces(Build(values)));

        Assert.Equal($"Marketplaces:Skinport:{valueName}", exception.ConfigurationKey);
    }

    [Fact]
    public void ATooLongSlugAndAMalformedSwitchAreErrors()
    {
        var longSlug = ValidMarketplace();
        longSlug["Marketplaces:Skinport:Slug"] = new string('a', 81);
        var badSwitch = ValidMarketplace();
        badSwitch["Connectors:Skinport:DisplayEnabled"] = "maybe";

        Assert.Throws<MarketplaceConfigurationException>(() => MarketplaceConfigurationReader.ReadMarketplaces(Build(longSlug)));
        var exception = Assert.Throws<MarketplaceConfigurationException>(() => MarketplaceConfigurationReader.ReadMarketplaces(Build(badSwitch)));
        Assert.Equal("Connectors:Skinport:DisplayEnabled", exception.ConfigurationKey);
    }

    [Fact]
    public void AnIndexDefinitionIsReadWithItsBaseDateAndTheDefaultBaseValue()
    {
        var definition = Assert.Single(MarketplaceConfigurationReader.ReadIndexes(Build(new Dictionary<string, string?>
        {
            ["Indexes:Definitions:vei-cs2-100:Name"] = "VEI CS2 100",
            ["Indexes:Definitions:vei-cs2-100:GameSlug"] = "cs2",
            ["Indexes:Definitions:vei-cs2-100:BaseDateUtc"] = "2027-01-01",
        })));

        Assert.Equal("vei-cs2-100", definition.ConfigurationKey);
        Assert.Equal(1000m, definition.BaseValue);
        Assert.Equal(new DateOnly(2027, 1, 1), definition.BaseDate);
        Assert.False(definition.IsDirectValue);
    }

    [Fact]
    public void AnEmptyBaseDateIsNullAndDirectValueIsRecognised()
    {
        var definitions = MarketplaceConfigurationReader.ReadIndexes(Build(new Dictionary<string, string?>
        {
            ["Indexes:Definitions:a:Name"] = "A",
            ["Indexes:Definitions:a:BaseDateUtc"] = "",
            ["Indexes:Definitions:b:Name"] = "B",
            ["Indexes:Definitions:b:Weighting"] = "DirectValue",
        }));

        Assert.Null(definitions[0].BaseDate);
        Assert.False(definitions[0].IsDirectValue);
        Assert.True(definitions[1].IsDirectValue);
    }

    [Fact]
    public void AMalformedBaseDateIsAnError()
    {
        var exception = Assert.Throws<MarketplaceConfigurationException>(() => MarketplaceConfigurationReader.ReadIndexes(Build(new Dictionary<string, string?>
        {
            ["Indexes:Definitions:a:Name"] = "A",
            ["Indexes:Definitions:a:BaseDateUtc"] = "01/01/2027",
        })));

        Assert.Equal("Indexes:Definitions:a:BaseDateUtc", exception.ConfigurationKey);
    }
}
