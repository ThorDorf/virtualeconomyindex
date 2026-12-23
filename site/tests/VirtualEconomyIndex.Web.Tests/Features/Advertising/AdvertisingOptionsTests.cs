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
        [WebPageTypes.EditorialHub, WebPageTypes.Author, WebPageTypes.Company, WebPageTypes.Legal, WebPageTypes.Pricing];

    [Fact]
    public void Everything_is_off_as_shipped()
    {
        using var factory = new HostingWebApplicationFactory();
        var options = factory.Services.GetRequiredService<IOptions<AdvertisingOptions>>().Value;
        var slots = factory.Services.GetRequiredService<IOptions<AdvertisingSlotOptions>>().Value;

        Assert.False(options.Enabled);
        Assert.False(options.ServeWithoutConsent);
        Assert.Equal(AdvertisingNetworkName.None, options.Network);
        Assert.All(Enum.GetValues<AdvertisingSlotName>(), slot => Assert.False(slots.IsSlotEnabled(slot)));
        Assert.Equal(["tradeit.gg", "waxpeer.com"], options.BlockedAdvertiserDomains.Where(domain => domain.Value).Select(domain => domain.Key).Order(StringComparer.Ordinal));
    }

    /// <summary>The table of plan section 3.3. The letters: L leaderboard, C in the content (once, until the rule on the number of sections exists), R rail, A after the content, F fixed to the bottom.</summary>
    [Theory]
    [InlineData("LCAF", "Home", "GameHub")]
    [InlineData("LRAF", "ItemList", "ContainerList", "CollectionList", "AllItems", "Movers")]
    [InlineData("LCRAF", "Item", "Variant", "Case", "Collection", "Article", "Glossary", "Methodology", "Release", "MarketplaceList", "MarketplaceProfile", "MarketplaceComparison", "IndexList", "Index", "Statistics")]
    [InlineData("lRA", "Tool")]
    [InlineData("RA", "SearchResults")]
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
    [InlineData("Advertising:Network", "AdSense", "cannot show its advertisements yet")]
    [InlineData("Advertising:PageTypes:Tool:Anchor:Mobile", "true", "MON-4")]
    [InlineData("Advertising:PageTypes:Tool:Leaderboard:Mobile", "true", "MON-4")]
    [InlineData("Advertising:PageTypes:Item:InContent:MaximumPerPage", "3", "from 1 to 2")]
    [InlineData("Advertising:PageTypes:Item:Rail:MaximumPerPage", "2", "from 1 to 1")]
    [InlineData("Advertising:AdsTxt:Mode", "Inline", "Lines")]
    [InlineData("Advertising:AdsTxt:Mode", "Redirect", "RedirectUrl")]
    [InlineData("Advertising:HousePromotions:TradeUp:ActionUrl", "//example.com/", "a path on this site")]
    public void A_wrong_value_stops_the_application(string key, string value, string message)
    {
        using var factory = new HostingWebApplicationFactory(additionalSettings: new Dictionary<string, string?> { ["Advertising:Enabled"] = "true", [key] = value });

        var exception = Assert.ThrowsAny<Exception>(() => factory.Services);

        Assert.Contains(message, exception.ToString(), StringComparison.Ordinal);
    }

    private static string Describe(Dictionary<AdvertisingSlotName, AdvertisingPlacementOptions> slots) => string.Concat(slots.OrderBy(slot => slot.Key switch
    {
        AdvertisingSlotName.Leaderboard => 0,
        AdvertisingSlotName.InContent => 1,
        AdvertisingSlotName.Rail => 2,
        AdvertisingSlotName.AfterContent => 3,
        _ => 4,
    }).Select(slot => (slot.Key, slot.Value.Desktop, slot.Value.Mobile, slot.Value.MaximumPerPage) switch
    {
        (AdvertisingSlotName.Leaderboard, true, true, 1) => "L",
        (AdvertisingSlotName.Leaderboard, true, false, 1) => "l",
        (AdvertisingSlotName.InContent, true, true, 1) => "C",
        (AdvertisingSlotName.Rail, true, false, 1) => "R",
        (AdvertisingSlotName.AfterContent, true, true, 1) => "A",
        (AdvertisingSlotName.Anchor, false, true, 1) => "F",
        _ => "?",
    }));
}
