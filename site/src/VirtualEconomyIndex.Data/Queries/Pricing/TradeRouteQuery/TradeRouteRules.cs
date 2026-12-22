#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>How a trip sells in a game, and which prices count.</summary>
/// <param name="SellsByOffer">True to sell with an offer at the lowest price of the second market, false to sell to its highest buy order.</param>
/// <param name="MaximumPriceRatio">A price more than this many times above or below the reference price does not count; 0 counts all.</param>
/// <param name="MinimumTradedDays">The days with trades the item needs in the last 30; 0 asks for none.</param>
/// <param name="MaximumReportAgeMinutes">The largest age of a price that a player reported; 0 takes every price that the item page shows.</param>
public sealed record TradeRouteRules(bool SellsByOffer = false, decimal MaximumPriceRatio = 0m, int MinimumTradedDays = 0, int MaximumReportAgeMinutes = 0);
