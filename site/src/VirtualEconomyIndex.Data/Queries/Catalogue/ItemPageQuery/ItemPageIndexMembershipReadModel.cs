namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>A current constituent (<c>effective_to_date IS NULL</c>) of an index that is one of the item's variants.</summary>
public sealed record ItemPageIndexMembershipReadModel(
    string IndexSlug,
    string IndexName,
    int VariantIdentifier,
    decimal Weight);
