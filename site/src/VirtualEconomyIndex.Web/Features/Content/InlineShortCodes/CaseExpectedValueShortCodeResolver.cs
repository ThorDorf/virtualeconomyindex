using Microsoft.AspNetCore.Html;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;

namespace VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;

/// <summary><c>{{case-expected-value:case}}</c>: the expected value of one opening at current prices.</summary>
public sealed class CaseExpectedValueShortCodeResolver(
    IContainerPageQuery containerPageQuery,
    InlineValueHtml values,
    IOptions<InlineShortCodeOptions> options) : InlineShortCodeResolver("case-expected-value")
{
    private const string DollarCode = "USD";

    protected override async ValueTask<IHtmlContent?> ResolveValueAsync(ShortCodeInvocation invocation, ShortCodeContext context, CancellationToken cancellationToken)
    {
        if (!HasArguments(invocation, 1))
        {
            return null;
        }

        var container = await containerPageQuery.GetAsync(GetGameSlug(context, options), invocation.Arguments[0], cancellationToken);
        var valuation = container?.Valuation;
        return valuation is null
            ? null
            : values.Money(valuation.ExpectedValue, DollarCode, values.CaseValuationSource, valuation.CalculatedAtUtc);
    }
}
