using VirtualEconomyIndex.Web.Components.Formatting;

namespace VirtualEconomyIndex.Web.Tests.Components.Formatting;

/// <summary>A page of a game whose prices are in its own currency.</summary>
internal sealed class FixedPageCurrency : IPageCurrency
{
    public string? GameCurrencyCode => "OSRSCOINS";
}
