using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Web.Components.Formatting;

namespace VirtualEconomyIndex.Web.Features.Accounts;

/// <summary>Lets the alert job write prices exactly as the pages do.</summary>
internal sealed class PriceTextFormatter(IDisplayFormatter formatter) : IPriceTextFormatter
{
    public string FormatPrice(decimal amount, string currencyCode) => formatter.FormatPrice(amount, currencyCode);

    public string FormatChangePercent(decimal changePercent) => formatter.FormatChangePercent(changePercent);
}
