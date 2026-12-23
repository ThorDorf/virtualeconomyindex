#pragma warning disable IDE0130 // Convention 1: the namespace is the project name plus the area folder only.
namespace VirtualEconomyIndex.Data.Writers;

/// <summary>
/// One row to upsert into <c>marketplace_listing_summaries</c>: every column except <c>last_changed_at_utc</c> and
/// <c>last_seen_at_utc</c>, which the writer sets. <see cref="HasChanged"/> is the caller's decision that price or quantity
/// differ from the current state; only then are the value columns and <c>last_changed_at_utc</c> overwritten.
/// A delisting is <see cref="LowestPrice"/> null with <see cref="Quantity"/> 0. <see cref="HighestBuyOrderPrice"/>
/// and <see cref="ReportedAtUtc"/> are always overwritten.
/// </summary>
public sealed record ListingSummaryRow(
    int VariantIdentifier,
    decimal? LowestPrice,
    int? Quantity,
    decimal? MedianPrice,
    decimal? HighestBuyOrderPrice,
    int? SalesCountLast24Hours,
    string? ListingUrl,
    bool HasChanged,
    DateTime? ReportedAtUtc = null);
