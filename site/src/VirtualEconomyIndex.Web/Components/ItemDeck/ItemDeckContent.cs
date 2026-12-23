using VirtualEconomyIndex.Web.Components.Breadcrumb;

namespace VirtualEconomyIndex.Web.Components.ItemDeck;

/// <summary>The opening of a page: well-known items side by side, each with its picture on a colour of its own, to swipe through.</summary>
/// <param name="Heading">The heading of the page.</param>
/// <param name="Trail">The breadcrumb above it.</param>
/// <param name="ActionText">What the button beside the heading opens, such as "All 4,682 items".</param>
/// <param name="ActionUrl">Where it leads; null for no button.</param>
/// <param name="Items">The items, in the order they are shown.</param>
public sealed record ItemDeckContent(
    string Heading,
    IReadOnlyList<BreadcrumbItem> Trail,
    string ActionText,
    string? ActionUrl,
    IReadOnlyList<ItemDeckItem> Items);
