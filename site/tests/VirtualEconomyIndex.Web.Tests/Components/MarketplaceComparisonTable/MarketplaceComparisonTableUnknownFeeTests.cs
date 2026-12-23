using Microsoft.AspNetCore.Mvc.ViewComponents;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Web.Components.MarketplaceComparisonTable;
using VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Components.MarketplaceComparisonTable;

/// <summary>An offer whose buyer fee is not confirmed is named once below the table, and stops a "Lowest" badge that it could prove wrong.</summary>
public sealed class MarketplaceComparisonTableUnknownFeeTests : IDisposable
{
    private readonly HostingWebApplicationFactory factory = new();

    public void Dispose() => factory.Dispose();

    [Fact]
    public void An_unknown_fee_is_named_once_below_the_table()
    {
        var offer = MarketplaceComparisonTableFixtures.EightOffers[0] with { TotalBuyerPrice = null };

        var model = Build(offer);

        Assert.Equal($"Prices before buyer fees at {offer.Name}: we have not confirmed those fees yet.", model.UnconfirmedFeesText);
        Assert.DoesNotContain("confirmed", model.Rows[0].SummaryText, StringComparison.Ordinal);
        Assert.False(model.Rows[0].IsLowest);
        Assert.Null(Build(MarketplaceComparisonTableFixtures.EightOffers[0]).UnconfirmedFeesText);
    }

    [Fact]
    public void A_cheaper_ask_with_an_unknown_fee_leaves_the_table_without_a_lowest_badge()
    {
        var known = MarketplaceComparisonTableFixtures.EightOffers[0];

        var rows = Rows(known with { LowestAsk = 30m, TotalBuyerPrice = null }, known);

        Assert.DoesNotContain(rows, row => row.IsLowest);
    }

    [Fact]
    public void A_dearer_ask_with_an_unknown_fee_does_not_take_the_badge_away()
    {
        var known = MarketplaceComparisonTableFixtures.EightOffers[0];

        var rows = Rows(known, known with { LowestAsk = 40m, TotalBuyerPrice = null });

        Assert.True(rows[0].IsLowest);
        Assert.False(rows[1].IsLowest);
    }

    [Fact]
    public void An_equal_ask_with_an_unknown_fee_does_not_take_the_badge_away()
    {
        var known = MarketplaceComparisonTableFixtures.EightOffers[0];

        var rows = Rows(known with { LowestAsk = known.TotalBuyerPrice, TotalBuyerPrice = null }, known);

        Assert.True(rows[1].IsLowest);
    }

    private IReadOnlyList<MarketplaceComparisonRowModel> Rows(params MarketplaceOffer[] offers) => Build(offers).Rows;

    private MarketplaceComparisonTableViewModel Build(params MarketplaceOffer[] offers)
    {
        using var scope = factory.Services.CreateScope();
        var component = ActivatorUtilities.CreateInstance<MarketplaceComparisonTableViewComponent>(scope.ServiceProvider);
        var result = Assert.IsType<ViewViewComponentResult>(component.Invoke(offers, "Item", "/methodology/marketplace-fees/"));
        return Assert.IsType<MarketplaceComparisonTableViewModel>(result.ViewData!.Model);
    }
}
