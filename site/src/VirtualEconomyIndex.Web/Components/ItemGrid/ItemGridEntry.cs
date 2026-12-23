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
    string? WatchPath = null,
    string? CurrencyCode = null)
{
    /// <summary>The <see cref="WatchPath"/> of a card that gets no star, because it shows a version whose address is not known.</summary>
    public const string NotWatchable = "none";

    /// <summary>One quiet line of the parts that are known, such as the version of the item and what is said about its price.</summary>
    public static string? NoteOf(params ReadOnlySpan<string?> parts)
    {
        var known = parts.ToArray().Where(part => !string.IsNullOrWhiteSpace(part)).ToList();
        return known.Count == 0 ? null : string.Join(" · ", known);
    }
}
