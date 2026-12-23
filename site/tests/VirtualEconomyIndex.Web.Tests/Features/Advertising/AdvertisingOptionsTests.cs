using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Components.AdvertisingSlot;
using VirtualEconomyIndex.Web.Features.Advertising.Options;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Features.Advertising;

/// <summary>Tasks MON-001 and MON-002: the shipped configuration and what stops the application.</summary>
public sealed class AdvertisingOptionsTests
{
    private static readonly string[] PageTypesWithoutSlots =
        [WebPageTypes.EditorialHub, WebPageTypes.Author, WebPageTypes.Company, WebPageTypes.Legal, WebPageTypes.Pricing, WebPageTypes.SearchResults];

    [Fact]
    public void Everything_is_off_as_shipped()
    {
        using var factory = new HostingWebApplicationFactory();
        var options = factory.Services.GetRequiredService<IOptions<AdvertisingOptions>>().Value;
        var slots = factory.Services.GetRequiredService<IOptions<AdvertisingSlotOptions>>().Value;

        Assert.False(options.Enabled);
        Assert.False(options.ServeWithoutConsent);
        Assert.Equal(AdvertisingNetworkName.None, options.Network);
        Assert.False(slots.Enabled);
        Assert.Equal([AdvertisingSlotName.Rail, AdvertisingSlotName.InContent, AdvertisingSlotName.AfterContent], Enum.GetValues<AdvertisingSlotName>().Where(slots.IsSlotEnabled));
        Assert.Equal(["tradeit.gg", "waxpeer.com"], options.BlockedAdvertiserDomains.Where(domain => domain.Value).Select(domain => domain.Key).Order(StringComparer.Ordinal));
    }

    /// <summary>The table of plan section 3.3. The letters: C in the content (once, until the rule on the number of sections exists), R rail, A after the content. No leaderboard, which would push the price down, and nothing fixed to the bottom, which Google allows on desktop only.</summary>
    [Theory]
    [InlineData("CA", "Home", "GameHub")]
    [InlineData("RA", "ItemList", "ContainerList", "CollectionList", "AllItems", "Movers")]
    [InlineData("CRA", "Item", "Variant", "Case", "Collection", "Article", "Glossary", "Methodology", "Release", "MarketplaceList", "MarketplaceProfile", "MarketplaceComparison", "IndexList", "Index", "Statistics")]
    [InlineData("RA", "Tool")]
    public void The_slots_of_each_page_type_are_those_of_the_plan(string expected, params string[] pageTypes)
    {
        using var factory = new HostingWebApplicationFactory();
        var options = factory.Services.GetRequiredService<IOptions<AdvertisingOptions>>().Value;

        Assert.All(pageTypes, pageType => Assert.Equal(expected, Describe(options.PageTypes[pageType])));
    }

    [Fact]
    public void Every_page_type_is_listed_or_has_no_slots_on_purpose()
    {
        using var factory = new HostingWebApplicationFactory();
        var options = factory.Services.GetRequiredService<IOptions<AdvertisingOptions>>().Value;

        Assert.Equal(
            WebPageTypes.All.Except(PageTypesWithoutSlots).Append("Tool").Order(StringComparer.Ordinal),
            options.PageTypes.Keys.Order(StringComparer.Ordinal));
    }

    [Theory]
    [InlineData("Advertising:Network", "AdSense", "PublisherIdentifier")]
    [InlineData("Advertising:Network", "AdSense", "AdUnitIdentifier")]
    [InlineData("Advertising:Network", "AdSense", "needs Consent:Enabled", "Consent:Enabled")]
    [InlineData("Advertising:Network", "NitroPay", "only show the advertisements of AdSense")]
    [InlineData("Advertising:Networks:AdSense:PublisherIdentifier", "ca-pub-0000000000000000", "sixteen digits")]
    [InlineData("Advertising:PageTypes:Tool:Anchor:Mobile", "true", "MON-4")]
    [InlineData("Advertising:PageTypes:Tool:Leaderboard:Mobile", "true", "MON-4")]
    [InlineData("Advertising:PageTypes:Item:InContent:MaximumPerPage", "3", "from 1 to 2")]
    [InlineData("Advertising:PageTypes:Item:Rail:MaximumPerPage", "2", "from 1 to 1")]
    [InlineData("Advertising:AdsTxt:Mode", "Inline", "Lines")]
    [InlineData("Advertising:AdsTxt:Mode", "Redirect", "RedirectUrl")]
    [InlineData("Advertising:HousePromotions:TradeUp:ActionUrl", "//example.com/", "a path on this site")]
    public void A_wrong_value_stops_the_application(string key, string value, string message, string? switchedOff = null)
    {
        using var factory = new HostingWebApplicationFactory(additionalSettings: new Dictionary<string, string?> { ["Advertising:Enabled"] = "true", [key] = value, [switchedOff ?? "Consent:Unused"] = "false" });

        var exception = Assert.ThrowsAny<Exception>(() => factory.Services);

        Assert.Contains(message, exception.ToString(), StringComparison.Ordinal);
    }

    private static string Describe(Dictionary<AdvertisingSlotName, AdvertisingPlacementOptions> slots) => string.Concat(slots.OrderBy(slot => slot.Key switch
    {
        AdvertisingSlotName.InContent => 1,
        AdvertisingSlotName.Rail => 2,
        AdvertisingSlotName.AfterContent => 3,
        _ => 4,
    }).Select(slot => (slot.Key, slot.Value.Desktop, slot.Value.Mobile, slot.Value.MaximumPerPage) switch
    {
        (AdvertisingSlotName.InContent, true, true, 1) => "C",
        (AdvertisingSlotName.Rail, true, false, 1) => "R",
        (AdvertisingSlotName.AfterContent, true, true, 1) => "A",
        (AdvertisingSlotName.Anchor, false, true, 1) => "F",
        _ => "?",
    }));
}
