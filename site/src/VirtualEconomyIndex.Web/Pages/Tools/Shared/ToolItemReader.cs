using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Slugs;

namespace VirtualEconomyIndex.Web.Pages.Tools.Shared;

/// <summary>Finds the item an address names, by its slug or by its name as older links have it.</summary>
public static class ToolItemReader
{
    private const int MaximumTextLength = 120;

    public static async Task<ItemPageReadModel?> FindAsync(this IItemPageQuery itemPageQuery, string gameSlug, string? text, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(itemPageQuery);
        var name = text?.Trim();
        if (string.IsNullOrEmpty(name) || name.Length > MaximumTextLength)
        {
            return null;
        }

        try
        {
            return await itemPageQuery.GetAsync(gameSlug, SlugGenerator.Generate(name, nameof(text), 0).Value, cancellationToken);
        }
        catch (ArgumentException)
        {
            // The text holds nothing a slug can have.
            return null;
        }
    }

    /// <summary>The variant the item page opens with; null for an item without variants.</summary>
    public static ItemPageVariantReadModel? DefaultVariant(this ItemPageReadModel item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return item.Variants.FirstOrDefault(variant => variant.Identifier == item.DefaultVariantIdentifier) ?? (item.Variants.Count > 0 ? item.Variants[0] : null);
    }
}
