namespace VirtualEconomyIndex.Worker.Distribution.DiscordBot.PriceCommand;

/// <summary>Finds the item a member means among all released games.</summary>
public interface IPricedItemFinder
{
    Task<IReadOnlyList<ItemSuggestion>> SuggestAsync(string text, CancellationToken cancellationToken);

    /// <summary>The item of a page address, or the best result for any other text; null when there is none.</summary>
    Task<FoundItem?> FindAsync(string textOrPagePath, CancellationToken cancellationToken);
}

/// <param name="Title">The name of the item or case.</param>
/// <param name="GameName">The name of its game.</param>
/// <param name="PagePath">The address of its page, which the member's choice sends back.</param>
public sealed record ItemSuggestion(string Title, string GameName, string PagePath);

/// <param name="GameSlug">The game.</param>
/// <param name="ItemSlug">The item; a case is an item too.</param>
/// <param name="PagePath">The page the answer leads to.</param>
public sealed record FoundItem(string GameSlug, string ItemSlug, string PagePath);
