using VirtualEconomyIndex.Web.Components.ChoiceControl;
using VirtualEconomyIndex.Web.Components.PictureNavigation;

namespace VirtualEconomyIndex.Web.Pages.ItemLists.List;

/// <summary>Everything that narrows a list down, in plain sight above it. Every choice is a link, so it works without JavaScript.</summary>
/// <param name="PicturesLabel">What the row of pictures chooses, for screen readers.</param>
/// <param name="Pictures">The groups of the list, its teams or its neighbours; empty when there is nothing to choose.</param>
/// <param name="Chips">The rows of words, such as the rarities and the wears.</param>
/// <param name="Price">The price slider, or null when the prices do not differ enough.</param>
/// <param name="ResultText">How many items the list has under this filter.</param>
/// <param name="ClearUrl">The list without any filter, or null when none is chosen.</param>
public sealed record ItemListFilterBar(
    string PicturesLabel,
    IReadOnlyList<PictureNavigationItem> Pictures,
    IReadOnlyList<ItemListChipRow> Chips,
    ItemListPriceSlider? Price,
    string ResultText,
    string? ClearUrl);

/// <summary>One filter as a row of chips.</summary>
public sealed record ItemListChipRow(string Label, IReadOnlyList<ItemListChip> Chips)
{
    /// <summary>A row with more chips than this stands last, so that on a phone the others are not a long swipe away, and stays one line on a wide screen.</summary>
    private const int LongRow = 12;

    public bool IsLong => Chips.Count > LongRow;
}

/// <summary>One chip. Choosing the current one again takes the filter away. <paramref name="Url"/> is null when the choice would find nothing beside the others.</summary>
public sealed record ItemListChip(string Text, string? Url, bool IsCurrent, string? ColourHex);

/// <summary>The price slider with two ends.</summary>
/// <param name="Stops">The amounts an end can stand on, lowest first. The first and the last set no limit.</param>
/// <param name="Bars">How many items lie between each stop and the next.</param>
/// <param name="FromIndex">The stop of the lower end.</param>
/// <param name="ToIndex">The stop of the upper end.</param>
/// <param name="ChosenText">The chosen prices in words.</param>
/// <param name="BaseUrl">The address without a price filter, for the script.</param>
/// <param name="Bands">A few ranges as links, for a page without JavaScript.</param>
public sealed record ItemListPriceSlider(
    IReadOnlyList<ItemListPriceStop> Stops,
    IReadOnlyList<int> Bars,
    int FromIndex,
    int ToIndex,
    string ChosenText,
    string BaseUrl,
    IReadOnlyList<ChoiceItem> Bands);

/// <summary>One stop: its amount as the address writes it and as the page shows it.</summary>
public sealed record ItemListPriceStop(string Value, string Text);
