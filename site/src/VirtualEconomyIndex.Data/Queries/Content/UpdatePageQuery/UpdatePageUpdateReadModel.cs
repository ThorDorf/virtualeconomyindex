#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Queries.Content;

/// <summary>The <c>game_updates</c> row. All times are Coordinated Universal Time.</summary>
public sealed record UpdatePageUpdateReadModel(
    int Identifier,
    GameUpdateType UpdateType,
    string Title,
    string Slug,
    string? SourceUrl,
    DateTime PublishedAtUtc,
    DateTime? EndsAtUtc,
    DateTime? EventModeStartedAtUtc,
    DateTime? EventModeEndedAtUtc);
