using VirtualEconomyIndex.Web.Pages.Tools.Shared.MarketplaceFees;

namespace VirtualEconomyIndex.Web.Pages.Tools.ProfitCalculator;

/// <summary>One line of the result table. A fee line also names its rate and the marketplace whose fee page it comes from; without a confirmed fee both the rate and the amount are null.</summary>
public sealed record ProfitLine(string LabelKey, long? Cents, string? Rate = null, ToolMarketplaceFee? Marketplace = null);
