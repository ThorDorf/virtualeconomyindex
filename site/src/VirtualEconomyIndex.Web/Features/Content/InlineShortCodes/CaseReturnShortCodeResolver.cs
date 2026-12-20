using Microsoft.AspNetCore.Html;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;

namespace VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;

/// <summary><c>{{case-return:case}}</c>: the expected value as a percent of the opening cost (the stored return ratio times 100).</summary>
public sealed class CaseReturnShortCodeResolver(
    IContainerPageQuery containerPageQuery,
    InlineValueHtml values,
    IOptions<InlineShortCodeOptions> options) : InlineShortCodeResolver("case-return")
{
    private const decimal PercentPerRatio = 100m;

    protected override async ValueTask<IHtmlContent?> ResolveValueAsync(ShortCodeInvocation invocation, ShortCodeContext context, CancellationToken cancellationToken)
    {
        if (!HasArguments(invocation, 1))
        {
            return null;
        }

        var container = await containerPageQuery.GetAsync(GetGameSlug(context, options), invocation.Arguments[0], cancellationToken);
        return container?.Valuation is null ? null : values.SharePercent(container.Valuation.ReturnRatio * PercentPerRatio);
    }
}
