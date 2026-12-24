#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>The game of a list, with the code of its own currency when its prices are in that (decision URL-3), otherwise null.</summary>
public sealed record MoversGameReadModel(short Identifier, string Slug, string Name, string ShortName, string? NativeCurrencyCode = null);
