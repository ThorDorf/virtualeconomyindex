using VirtualEconomyIndex.Domain.Site;

#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Data.Queries.Search;
#pragma warning restore IDE0130

/// <summary>
/// One search result. <see cref="ReferencePrice"/> and <see cref="Change7DaysPercent"/> are set for item and container
/// documents that have a reference price (the default variant), otherwise <c>null</c>.
/// <see cref="ImageSourceUrl"/> is the picture address of the catalogue for item and container documents.
/// </summary>
public sealed record SearchResultReadModel(
    SearchDocumentType DocumentType,
    int EntityIdentifier,
    string Title,
    string UrlPath,
    string? ImageFileName,
    string? GameSlug,
    bool IsPrefixMatch,
    PriceReadModel? ReferencePrice,
    decimal? Change7DaysPercent,
    string? ImageSourceUrl = null);
