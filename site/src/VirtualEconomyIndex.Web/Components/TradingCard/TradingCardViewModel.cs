namespace VirtualEconomyIndex.Web.Components.TradingCard;

/// <summary>The data the card view prints.</summary>
/// <param name="Content">The card.</param>
/// <param name="Tint">The value of <c>data-item-tint</c>.</param>
/// <param name="CssClass">The class with the modifiers of the look.</param>
/// <param name="Ridges">The points of the price line and of its echoes, each closed below the card.</param>
/// <param name="ViewBox">The part of the drawing that is seen; the closing lines are outside it.</param>
public sealed record TradingCardViewModel(TradingCardContent Content, string Tint, string CssClass, IReadOnlyList<string> Ridges, string ViewBox);
