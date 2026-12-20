using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Pages.Items.Item;

namespace VirtualEconomyIndex.Web.Pages.Items.Variant;

/// <summary>
/// Turns the context of the item page (built by <see cref="ItemPageContextFactory"/> for the default variant) into the
/// context of one variant: the variant of the address, the comparison rows of <see cref="IVariantPageQuery"/> (the same rows
/// as <see cref="IMarketplaceComparisonQuery"/>) and <see cref="ItemPageContext.IsVariantPage"/> true.
/// </summary>
public static class VariantPageContextBuilder
{
    /// <summary>The context of the variant, or null when the item read model does not list the variant.</summary>
    public static ItemPageContext? Build(ItemPageContext itemContext, VariantPageReadModel variantPage)
    {
        ArgumentNullException.ThrowIfNull(itemContext);
        ArgumentNullException.ThrowIfNull(variantPage);

        var variant = itemContext.Item.Variants.FirstOrDefault(candidate => candidate.Identifier == variantPage.Variant.Identifier);
        if (variant is null)
        {
            return null;
        }

        return itemContext with
        {
            SelectedVariant = variant,
            IsVariantPage = true,
            Comparison = new MarketplaceComparisonReadModel(variant.Identifier, variantPage.Marketplaces),
        };
    }
}
