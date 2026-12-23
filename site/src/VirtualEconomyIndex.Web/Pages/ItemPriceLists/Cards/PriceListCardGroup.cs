namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.Cards;

/// <summary>The cards under one heading.</summary>
public sealed record PriceListCardGroup(string Key, string Heading, IReadOnlyList<PriceListCard> Cards);
