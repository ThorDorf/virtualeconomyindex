using Microsoft.AspNetCore.Html;
using VirtualEconomyIndex.Data.Queries.Indexes;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;

namespace VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;

/// <summary><c>{{index-value:index}}</c>: the last daily close of the index.</summary>
public sealed class IndexValueShortCodeResolver(IIndexPageQuery indexPageQuery, InlineValueHtml values) : InlineShortCodeResolver("index-value")
{
    protected override async ValueTask<IHtmlContent?> ResolveValueAsync(ShortCodeInvocation invocation, ShortCodeContext context, CancellationToken cancellationToken)
    {
        if (!HasArguments(invocation, 1))
        {
            return null;
        }

        var index = await indexPageQuery.GetAsync(invocation.Arguments[0], cancellationToken);
        return index?.LastFinalClose is null ? null : values.IndexValue(index.LastFinalClose.Value);
    }
}
