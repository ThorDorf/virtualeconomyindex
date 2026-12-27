#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>An item with its picture and the address of its page.</summary>
public sealed record MarketplaceItemReadModel(string Name, string? ImageSourceUrl, string PagePath, string Slug, string? AttributesJson);
