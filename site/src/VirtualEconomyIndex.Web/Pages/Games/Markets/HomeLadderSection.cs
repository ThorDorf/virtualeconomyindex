using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Pages.Home.Shell;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Games.Markets;

/// <summary>"Same item, different price" on the home page: the largest gap of the first game with a Markets page.</summary>
public sealed class HomeLadderSection(MarketsReader reader, IMarketplaceComparisonQuery comparisonQuery, IDisplayFormatter formatter) : IPageSection<HomePageContext>
{
    private const int MinimumStepCount = 3;

    public int Order => 300;

    public string PartialPath => "~/Pages/Games/Markets/_HomeLadder.cshtml";

    public async ValueTask<object?> BuildModelAsync(HomePageContext context, CancellationToken cancellationToken)
    {
        if ((await reader.GetGamesAsync(cancellationToken)).FirstOrDefault() is not { } game
            || await reader.ReadAsync(game.Slug, cancellationToken) is not { } content)
        {
            return null;
        }

        var item = content.Trades.Count > 0 ? content.Trades[0] : content.Differences[0];
        var comparison = await comparisonQuery.GetAsync(item.VariantIdentifier, cancellationToken);
        var steps = (comparison?.Rows ?? [])
            .Select(row => (row.MarketplaceName, formatter.FormatPrice((row.TotalBuyerPrice ?? row.ListedAsk).Amount)))
            .ToList();
        return steps.Count < MinimumStepCount ? null : new HomeLadder(item, steps, MarketsPaths.Of(game.Slug));
    }
}
