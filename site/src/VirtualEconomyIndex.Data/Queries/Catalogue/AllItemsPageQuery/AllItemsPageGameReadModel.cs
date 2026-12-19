namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>The game whose items are listed.</summary>
public sealed record AllItemsPageGameReadModel(short GameIdentifier, string Slug, string Name, string ShortName);
