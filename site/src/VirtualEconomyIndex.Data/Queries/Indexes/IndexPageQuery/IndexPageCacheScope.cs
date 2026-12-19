#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Indexes;

/// <summary>The cached result of resolving a slug, so the page carries the tag <c>index:{id}</c>.</summary>
public sealed record IndexPageCacheScope(short IndexIdentifier);
