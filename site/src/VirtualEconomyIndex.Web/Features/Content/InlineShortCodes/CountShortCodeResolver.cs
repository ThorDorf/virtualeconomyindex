using Microsoft.AspNetCore.Html;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Marketplaces;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;

namespace VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;

/// <summary>
/// <c>{{count:marketplaces|items|games|variants|cases|collections}}</c>. All are counted over the open games, as on the home page and <c>/marketplaces/</c>. No query
/// carries a total of variants, cases or collections, so those three show the missing value (convention W10).
/// </summary>
public sealed class CountShortCodeResolver(IGameMarketplacesQuery gameMarketplacesQuery, IGameListQuery gameListQuery, InlineValueHtml values) : InlineShortCodeResolver("count")
{
    internal const string Marketplaces = "marketplaces";
    internal const string Items = "items";
    internal const string Games = "games";

    protected override async ValueTask<IHtmlContent?> ResolveValueAsync(ShortCodeInvocation invocation, ShortCodeContext context, CancellationToken cancellationToken)
    {
        if (!HasArguments(invocation, 1))
        {
            return null;
        }

        var count = invocation.Arguments[0] switch
        {
            Marketplaces => (await gameMarketplacesQuery.GetAsync(cancellationToken)).SelectMany(game => game.Marketplaces).DistinctBy(place => place.MarketplaceIdentifier).Count(),
            Items => (await gameListQuery.GetAsync(cancellationToken)).Games.Sum(game => game.ItemCount),
            Games => (await gameListQuery.GetAsync(cancellationToken)).Games.Count,
            _ => 0,
        };
        return count == 0 ? null : values.Count(count);
    }
}
