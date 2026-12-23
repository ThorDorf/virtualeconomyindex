#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Indexes;

/// <summary>A live index as stored.</summary>
internal sealed record IndexListQuerySourceRow(
    short Identifier,
    string Slug,
    string Name,
    string? GameSlug,
    decimal? CurrentValue,
    DateTime? CurrentValueAtUtc,
    decimal? PreviousCloseValue,
    string? GameName,
    string? CurrencyCode,
    decimal Divisor);
