using Microsoft.AspNetCore.Html;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;

namespace VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;

/// <summary><c>{{first-observation-date}}</c>: the date of the site's first price observation, from configuration.</summary>
public sealed class FirstObservationDateShortCodeResolver(IOptions<InlineShortCodeOptions> options, InlineValueHtml values) : InlineShortCodeResolver("first-observation-date")
{
    protected override ValueTask<IHtmlContent?> ResolveValueAsync(ShortCodeInvocation invocation, ShortCodeContext context, CancellationToken cancellationToken) =>
        Result(HasArguments(invocation, 0) && options.Value.FirstObservationDate is { } date ? values.Date(date) : null);
}
