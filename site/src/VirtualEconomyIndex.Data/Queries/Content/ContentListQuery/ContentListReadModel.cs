using VirtualEconomyIndex.Domain.Site;

#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Data.Queries.Content;
#pragma warning restore IDE0130

/// <summary>A page of the editorial pages of one content type. <see cref="TotalCount"/> counts all pages.</summary>
public sealed record ContentListReadModel(
    ContentType ContentType,
    IReadOnlyList<ContentListEntryReadModel> Pages,
    int TotalCount);
