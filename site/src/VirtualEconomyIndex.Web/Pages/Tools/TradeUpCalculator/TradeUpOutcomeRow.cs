using VirtualEconomyIndex.Domain.Calculators.TradeUpContract;

namespace VirtualEconomyIndex.Web.Pages.Tools.TradeUpCalculator;

/// <summary>One line of the outcome table: the calculated outcome with what the page shows beside it.</summary>
public sealed record TradeUpOutcomeRow(TradeUpOutcome Outcome, string CollectionName, DateTimeOffset? ObservedAt, string? ImageKey);
