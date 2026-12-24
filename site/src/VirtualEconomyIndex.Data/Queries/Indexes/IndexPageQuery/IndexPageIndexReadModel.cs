#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Indexes;

/// <summary>The index itself. <paramref name="GameSlug"/> is <c>null</c> for a composite index.</summary>
public sealed record IndexPageIndexReadModel(
    short Identifier,
    string Slug,
    string Name,
    string? GameSlug,
    decimal BaseValue,
    DateOnly BaseDate,
    decimal? CurrentValue,
    DateTime? CurrentValueAtUtc,
    decimal? PreviousCloseValue)
{
    public string? GameName { get; init; }

    /// <summary>The currency its prices are in.</summary>
    public string? CurrencyCode { get; init; }

    public decimal Divisor { get; init; }
}
