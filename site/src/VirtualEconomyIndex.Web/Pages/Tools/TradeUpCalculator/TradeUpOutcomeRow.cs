using VirtualEconomyIndex.Domain.Calculators.TradeUpContract;

namespace VirtualEconomyIndex.Web.Pages.Tools.TradeUpCalculator;

/// <summary>A calculated result with its picture.</summary>
public sealed record TradeUpOutcomeRow(TradeUpOutcome Outcome, string? ImageKey);
