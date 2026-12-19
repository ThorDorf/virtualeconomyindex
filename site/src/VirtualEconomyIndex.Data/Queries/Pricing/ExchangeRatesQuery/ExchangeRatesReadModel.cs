#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>The selectable currencies with their latest rate, ordered by <c>currencies.sort_order</c>, then by code.</summary>
public sealed record ExchangeRatesReadModel(IReadOnlyList<ExchangeRateReadModel> Rates);
