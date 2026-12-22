using Microsoft.AspNetCore.Html;
using VirtualEconomyIndex.Data.Queries.Marketplaces;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;

namespace VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;

/// <summary><c>{{fee-checked:marketplace}}</c>: the date the fees of the marketplace were last checked.</summary>
public sealed class FeeCheckedShortCodeResolver(IMarketplacePageQuery marketplacePageQuery, InlineValueHtml values) : InlineShortCodeResolver("fee-checked")
{
    protected override async ValueTask<IHtmlContent?> ResolveValueAsync(ShortCodeInvocation invocation, ShortCodeContext context, CancellationToken cancellationToken)
    {
        if (!HasArguments(invocation, 1))
        {
            return null;
        }

        var marketplace = await marketplacePageQuery.GetAsync(invocation.Arguments[0], cancellationToken);
        return marketplace?.Fees is { IsConfirmed: true, VerifiedOn: { } verifiedOn } ? values.Date(verifiedOn) : null;
    }
}
