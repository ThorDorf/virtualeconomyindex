#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>An item as a text names it.</summary>
public sealed record TextItemKey(string GameSlug, string ItemSlug);
