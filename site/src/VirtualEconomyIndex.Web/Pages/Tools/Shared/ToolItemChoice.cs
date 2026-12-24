using VirtualEconomyIndex.Data.Queries.Catalogue;

namespace VirtualEconomyIndex.Web.Pages.Tools.Shared;

/// <summary>What <see cref="ToolItemPicker"/> needs to know about the page it fills a strip for.</summary>
/// <param name="GameSlug">The game whose items are offered.</param>
/// <param name="CurrentSlug">The chosen item, or null.</param>
/// <param name="Kept">The fields of the address that stay when another item is chosen, the item itself excepted.</param>
/// <param name="Groups">The kinds of items to offer in words instead of <see cref="ToolsOptions.ItemGroups"/>, or null.</param>
/// <param name="Filter">Leaves out the items the tool has no answer for, or null when it has one for every item.</param>
/// <param name="Selection">Says the same as <paramref name="Filter"/> about items that a search found.</param>
public sealed record ToolItemChoice(
    string GameSlug,
    string? CurrentSlug,
    IReadOnlyList<KeyValuePair<string, string>> Kept,
    IReadOnlyList<string>? Groups = null,
    ItemListFilter? Filter = null,
    Func<IReadOnlyCollection<string>, CancellationToken, Task<IReadOnlySet<string>>>? Selection = null);
