using VirtualEconomyIndex.Data.Queries.Catalogue;

namespace VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;

internal static class ItemPageReadModelExtensions
{
    /// <summary>The variant with the slug, or the default variant when <paramref name="variantSlug"/> is <c>null</c>.</summary>
    public static ItemPageVariantReadModel? FindVariant(this ItemPageReadModel? item, string? variantSlug)
    {
        if (item is null)
        {
            return null;
        }

        return variantSlug is null
            ? item.Variants.FirstOrDefault(variant => variant.Identifier == item.DefaultVariantIdentifier)
            : item.Variants.FirstOrDefault(variant => string.Equals(variant.Slug, variantSlug, StringComparison.Ordinal));
    }
}
