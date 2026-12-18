namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>The game and the category behind two slugs, cached first so the read model can carry its cache tags.</summary>
internal sealed record ItemListScope(
    short GameIdentifier,
    string GameSlug,
    string GameName,
    string GameShortName,
    int? CategoryIdentifier,
    string? CategoryPath,
    string? CategoryName,
    string? ParentCategoryPath,
    string? ParentCategoryName);
