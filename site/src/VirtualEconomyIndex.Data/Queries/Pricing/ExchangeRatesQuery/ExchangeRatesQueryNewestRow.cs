#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>
/// The newest rate of one currency as the statement returns it. The provider cannot read a <c>DATE</c> column into
/// <c>DateOnly</c> in a projection, so the date arrives as year, month and day (the convention of PriceHistoryQuery).
/// </summary>
internal sealed record ExchangeRatesQueryNewestRow(
    short CurrencyIdentifier,
    decimal UnitsPerUnitedStatesDollar,
    int RateYear,
    int RateMonth,
    int RateDay,
    string SourceName);
