using VirtualEconomyIndex.Web.Components.RarityBadge;

namespace VirtualEconomyIndex.Web.Components.ItemGrid;

/// <summary>One item of the grid; the members are the parameters of the item card.</summary>
public sealed record ItemGridEntry(
    string Name,
    string? Url,
    string? ImageKey,
    decimal? Price,
    decimal? ChangePercent = null,
    string? ChangeWindow = null,
    RarityGrade? Grade = null,
    string? Note = null,
    int? Tint = null,
    string? CurrencyCode = null);
