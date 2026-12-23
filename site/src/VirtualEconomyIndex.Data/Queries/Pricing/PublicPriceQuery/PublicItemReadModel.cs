#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>An item. In a list <paramref name="Versions"/> holds the default version only.</summary>
public sealed record PublicItemReadModel(string Slug, string Name, string PagePath, IReadOnlyList<PublicVersionReadModel> Versions);
