using Microsoft.AspNetCore.Html;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;

namespace VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;

/// <summary>
/// Base of the resolvers of one inline value code: it answers for the code name and wraps the value in an
/// <see cref="InlineShortCodeResult"/>. A <c>null</c> value is the missing value (the engine shows the dash).
/// </summary>
public abstract class InlineShortCodeResolver(string codeName) : IShortCodeResolver
{
    public bool CanResolve(ShortCodeInvocation invocation)
    {
        ArgumentNullException.ThrowIfNull(invocation);
        return string.Equals(invocation.Name, codeName, StringComparison.Ordinal);
    }

    public async ValueTask<ShortCodeResult?> ResolveAsync(ShortCodeInvocation invocation, ShortCodeContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(invocation);
        ArgumentNullException.ThrowIfNull(context);

        var html = await ResolveValueAsync(invocation, context, cancellationToken);
        return html is null ? null : new InlineShortCodeResult(html);
    }

    protected abstract ValueTask<IHtmlContent?> ResolveValueAsync(ShortCodeInvocation invocation, ShortCodeContext context, CancellationToken cancellationToken);

    /// <summary>True when the code has exactly <paramref name="count"/> arguments and none is empty.</summary>
    protected static bool HasArguments(ShortCodeInvocation invocation, int count) =>
        invocation.Arguments.Count == count && invocation.Arguments.All(argument => !string.IsNullOrWhiteSpace(argument));

    protected static string GetGameSlug(ShortCodeContext context, IOptions<InlineShortCodeOptions> options) =>
        string.IsNullOrWhiteSpace(context.GameSlug) ? options.Value.GameSlug : context.GameSlug;

    protected static ValueTask<IHtmlContent?> Result(IHtmlContent? html) => ValueTask.FromResult(html);
}
