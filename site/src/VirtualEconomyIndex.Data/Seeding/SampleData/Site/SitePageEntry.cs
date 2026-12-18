using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Seeding;

/// <summary>One page of the sample site before its <c>page_index_states</c> row exists: what it is, where it lives and how it is gated.</summary>
internal sealed record SitePageEntry(
    PageType PageType,
    int EntityIdentifier,
    short? GameIdentifier,
    string UrlPath,
    string Title,
    string SearchText,
    SearchDocumentType? DocumentType,
    IndexState State,
    string? DataQualityReason,
    bool IsReleasedInCohort,
    bool IsReleaseDayPage);
