#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>
/// One currency and its newest rate against the United States dollar. The code is a string, as in <c>PriceReadModel</c>:
/// the query cache serialises read models, and a value struct does not survive that round trip.
/// </summary>
public sealed record ExchangeRateReadModel(
    string CurrencyCode,
    string Name,
    string Symbol,
    byte DecimalPlaces,
    decimal UnitsPerUnitedStatesDollar,
    DateOnly RateDate,
    string SourceName);
