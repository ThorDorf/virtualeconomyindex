#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>The latest exchange rate of every selectable currency, for the currency script and the API (data model section 7).</summary>
public interface IExchangeRatesQuery
{
    /// <summary>Returns the rates. Never <c>null</c>; an empty list is possible only when no currency is selectable.</summary>
    Task<ExchangeRatesReadModel> GetAsync(CancellationToken cancellationToken);
}
