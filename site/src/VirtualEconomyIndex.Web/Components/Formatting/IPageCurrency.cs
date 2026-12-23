namespace VirtualEconomyIndex.Web.Components.Formatting;

/// <summary>The currency of the prices on the page of the current request.</summary>
public interface IPageCurrency
{
    /// <summary>The code of the game's own currency when the page belongs to a game whose prices are in it; otherwise null, which means United States dollars.</summary>
    string? GameCurrencyCode { get; }
}
