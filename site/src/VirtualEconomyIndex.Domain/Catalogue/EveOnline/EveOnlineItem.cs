#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Domain.Catalogue;

/// <summary>The <c>items.attributes</c> of an EVE Online item.</summary>
/// <param name="ItemIdentifier">The type identifier of the game.</param>
/// <param name="MarketGroup">The market group the item is listed in, for example "Standard Frigates".</param>
public sealed record EveOnlineItem(int ItemIdentifier, string MarketGroup) : IItemAttributes;
