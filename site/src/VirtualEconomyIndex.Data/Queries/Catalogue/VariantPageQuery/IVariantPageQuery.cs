#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>One variant with its marketplace rows and period statistics (data model section 7, row <c>VariantPage</c>; product specification section 3.5).</summary>
public interface IVariantPageQuery
{
    /// <summary>
    /// Returns the variant, or <c>null</c> when the game, the item or the variant does not exist. A variant whose page is
    /// <c>Hidden</c> is returned; the page decides the status.
    /// </summary>
    Task<VariantPageReadModel?> GetAsync(string gameSlug, string itemSlug, string variantSlug, CancellationToken cancellationToken);
}
