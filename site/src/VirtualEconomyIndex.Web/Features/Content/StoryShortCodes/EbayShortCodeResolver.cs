using VirtualEconomyIndex.Web.Features.Content.ShortCodes;

namespace VirtualEconomyIndex.Web.Features.Content.StoryShortCodes;

/// <summary><c>{{ebay:Charizard}}</c>: a button to every card of that name on eBay, with the sentence eBay wants beside it.</summary>
public sealed class EbayShortCodeResolver : IShortCodeResolver
{
    internal const string PartialPath = "~/Pages/EditorialBlocks/Story/_EbayLink.cshtml";
    private const string CodeName = "ebay";

    public bool CanResolve(ShortCodeInvocation invocation)
    {
        ArgumentNullException.ThrowIfNull(invocation);
        return invocation.Name == CodeName;
    }

    public ValueTask<ShortCodeResult?> ResolveAsync(ShortCodeInvocation invocation, ShortCodeContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(invocation);
        ArgumentNullException.ThrowIfNull(context);
        return ValueTask.FromResult<ShortCodeResult?>(invocation.Arguments is [var name] && !string.IsNullOrWhiteSpace(context.GameSlug)
            ? new BlockShortCodeResult(PartialPath, new EbayLinkViewModel(context.GameSlug, name))
            : null);
    }
}
