using Microsoft.AspNetCore.Html;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;

namespace VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;

/// <summary><c>{{as-of}}</c>: today's date in Coordinated Universal Time.</summary>
public sealed class AsOfShortCodeResolver(TimeProvider timeProvider, InlineValueHtml values) : InlineShortCodeResolver("as-of")
{
    protected override ValueTask<IHtmlContent?> ResolveValueAsync(ShortCodeInvocation invocation, ShortCodeContext context, CancellationToken cancellationToken) =>
        Result(HasArguments(invocation, 0) ? values.Date(timeProvider.GetUtcNow()) : null);
}
