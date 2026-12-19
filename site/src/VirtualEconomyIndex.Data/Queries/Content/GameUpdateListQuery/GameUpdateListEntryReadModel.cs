using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Queries.Content;

/// <summary>One update or event in a list. <c>UrlPath</c> is the path of the linked content page, <c>null</c> when there is none.</summary>
public sealed record GameUpdateListEntryReadModel(
    int Identifier,
    GameUpdateType UpdateType,
    string Title,
    string Slug,
    DateTime PublishedAtUtc,
    DateTime? EndsAtUtc,
    string? UrlPath,
    bool IsEventModeActive);
