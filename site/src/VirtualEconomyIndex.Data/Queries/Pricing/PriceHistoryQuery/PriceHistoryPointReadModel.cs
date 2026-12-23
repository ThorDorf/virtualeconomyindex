#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>
/// One bucket. <see cref="IsCarriedForward"/> is true when the bucket has no row: all four prices then equal the previous
/// close and <see cref="Quantity"/> is the previous quantity. <see cref="Quantity"/> is <c>null</c> when the source has none.
/// <see cref="IsImported"/> is true for a day before our own archive, calculated from imported history (decision DATA-10).
/// </summary>
public sealed record PriceHistoryPointReadModel(
    DateTime PeriodStartUtc,
    decimal Open,
    decimal High,
    decimal Low,
    decimal Close,
    int? Quantity,
    bool IsCarriedForward,
    bool IsImported = false);
