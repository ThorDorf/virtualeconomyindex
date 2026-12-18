using VirtualEconomyIndex.Domain.Site;

#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Data.Queries.Site;
#pragma warning restore IDE0130

/// <summary>The stored index state of one page. The state is returned as it is stored; the rule is not evaluated again.</summary>
public sealed record PageIndexStateReadModel(
    int Identifier,
    PageType PageType,
    short? GameIdentifier,
    int? EntityIdentifier,
    string UrlPath,
    IndexState State,
    bool PassesDataQuality,
    short? CohortNumber,
    ReleaseCohortStatus? CohortStatus,
    DateTime? ReleasedAtUtc,
    bool IsPruned,
    DateTime ContentChangedAtUtc,
    string? SitemapFileName);
