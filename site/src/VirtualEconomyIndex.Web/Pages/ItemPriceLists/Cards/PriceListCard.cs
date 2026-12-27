namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.Cards;

/// <summary>One price list as a card with its most interesting figure.</summary>
/// <param name="Name">What the figure is about: the list, or the goal of a training list.</param>
/// <param name="Url">The list.</param>
/// <param name="Figure">The figure, or null without prices.</param>
/// <param name="Note">The method or the item the figure belongs to.</param>
/// <param name="Tint">The colour of the list: a hue step of the design system.</param>
/// <param name="LinePoints">The line of the figure over the change window; empty without one.</param>
/// <param name="GroundPoints">The same line closed at the lower edge.</param>
/// <param name="ImageKey">The picture of the item the figure belongs to, or null.</param>
public sealed record PriceListCard(string Name, string Url, string? Figure, string? Note, int Tint, string LinePoints, string GroundPoints, string? ImageKey = null);
