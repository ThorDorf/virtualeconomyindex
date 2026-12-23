#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>What the tile of a text shows of its item. <see cref="Closes"/> is empty when the item has no price.</summary>
public sealed record TextItemReadModel(TextItemKey Key, string? ImageSourceUrl, IReadOnlyList<SparklinePointReadModel> Closes);
