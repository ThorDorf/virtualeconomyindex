using VirtualEconomyIndex.Web.Features.Content.ShortCodes;

namespace VirtualEconomyIndex.Web.Features.Content.TableShortCodes;

/// <summary><c>{{table:paying-marketplaces}}</c>: the marketplaces that pay the site, printed by the affiliate disclosure feature.</summary>
public sealed class PayingMarketplacesShortCodeResolver : IShortCodeResolver
{
    internal const string Key = "paying-marketplaces";
    private const string PartialPath = "~/Pages/EditorialBlocks/Tables/_PayingMarketplacesBlock.cshtml";

    public bool CanResolve(ShortCodeInvocation invocation) => TableShortCodeResolver.IsTable(invocation, Key);

    public ValueTask<ShortCodeResult?> ResolveAsync(ShortCodeInvocation invocation, ShortCodeContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(invocation);
        return ValueTask.FromResult<ShortCodeResult?>(
            invocation.Arguments.Count == 1 ? new BlockShortCodeResult(PartialPath, Key) : null);
    }
}
