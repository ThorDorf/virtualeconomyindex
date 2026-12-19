namespace VirtualEconomyIndex.Web.Features.Content.ShortCodes;

/// <summary>
/// Resolves short codes to the site's data. Each resolver is registered as a scoped service by the task that owns it;
/// the body builder asks them in registration order and uses the first whose <see cref="CanResolve"/> is true.
/// </summary>
public interface IShortCodeResolver
{
    bool CanResolve(ShortCodeInvocation invocation);

    /// <summary>The value of the code, or <c>null</c> when the data is missing; the body then shows the missing value.</summary>
    ValueTask<ShortCodeResult?> ResolveAsync(ShortCodeInvocation invocation, ShortCodeContext context, CancellationToken cancellationToken);
}
