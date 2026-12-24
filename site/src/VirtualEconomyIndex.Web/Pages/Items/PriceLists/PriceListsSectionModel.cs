using VirtualEconomyIndex.Web.Components.ChoiceControl;

namespace VirtualEconomyIndex.Web.Pages.Items.PriceLists;

/// <summary>The model of <c>_PriceLists.cshtml</c>.</summary>
/// <param name="Heading">The heading.</param>
/// <param name="ListsLabel">What the links are, for those who hear the page.</param>
/// <param name="Lists">A link to every price list of the game.</param>
public sealed record PriceListsSectionModel(string Heading, string ListsLabel, IReadOnlyList<ChoiceItem> Lists);
