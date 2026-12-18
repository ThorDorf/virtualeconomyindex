using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Seeding;

/// <summary>One of the six sample content pages; <paramref name="RelatedEntityType"/> is <c>Index</c> or <c>Marketplace</c> when the page belongs to one.</summary>
internal sealed record SiteSampleContentPage(
    ContentType ContentType,
    string UrlPath,
    string SourcePath,
    string Title,
    string Description,
    bool IsGameSpecific,
    string? RelatedEntityType,
    string? RelatedEntitySlug,
    int AgeInDays);
