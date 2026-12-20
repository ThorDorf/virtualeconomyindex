using Microsoft.AspNetCore.Html;
using VirtualEconomyIndex.Data.Queries.Indexes;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;

namespace VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;

/// <summary><c>{{index-base-date:index}}</c>: the base date of the index.</summary>
public sealed class IndexBaseDateShortCodeResolver(IIndexPageQuery indexPageQuery, InlineValueHtml values) : InlineShortCodeResolver("index-base-date")
{
    protected override async ValueTask<IHtmlContent?> ResolveValueAsync(ShortCodeInvocation invocation, ShortCodeContext context, CancellationToken cancellationToken)
    {
        if (!HasArguments(invocation, 1))
        {
            return null;
        }

        var index = await indexPageQuery.GetAsync(invocation.Arguments[0], cancellationToken);
        return index is null ? null : values.Date(index.Index.BaseDate);
    }
}
