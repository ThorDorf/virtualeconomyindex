namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>A current constituent (<c>effective_to_date IS NULL</c>) of an index that is one of the item's variants. <see cref="IsPageServed"/> is that of the index page.</summary>
public sealed record ItemPageIndexMembershipReadModel(
    string IndexSlug,
    string IndexName,
    bool IsPageServed,
    int VariantIdentifier,
    decimal Weight);
