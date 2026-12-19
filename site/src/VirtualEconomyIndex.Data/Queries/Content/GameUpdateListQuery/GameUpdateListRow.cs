using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Queries.Content;

/// <summary>An update as read from <c>game_updates</c> with the URL path of its content page.</summary>
internal sealed class GameUpdateListRow
{
    public int Identifier { get; init; }

    public GameUpdateType UpdateType { get; init; }

    public string Title { get; init; } = string.Empty;

    public string Slug { get; init; } = string.Empty;

    public DateTime PublishedAtUtc { get; init; }

    public DateTime? EndsAtUtc { get; init; }

    public DateTime? EventModeStartedAtUtc { get; init; }

    public DateTime? EventModeEndedAtUtc { get; init; }

    public string? UrlPath { get; init; }
}
