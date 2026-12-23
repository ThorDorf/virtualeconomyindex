using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Web.Pages.Tools.Shared;

/// <summary>The item a tool is about, printed by <c>_ToolPicture.cshtml</c>.</summary>
/// <param name="Name">The name of the item.</param>
/// <param name="ImageKey">Its picture.</param>
/// <param name="Url">Its page, or null while that page is hidden.</param>
/// <param name="Version">The version it is about, such as "Factory New", or null.</param>
public sealed record ToolPicture(string Name, string? ImageKey, string? Url, string? Version = null)
{
    public static ToolPicture Of(ItemPageReadModel item, ItemPageVariantReadModel? variant = null)
    {
        ArgumentNullException.ThrowIfNull(item);
        return new(
            ToolItemName.Shown(item.Item.Name),
            item.Item.ImageSourceUrl,
            item.IndexState == IndexState.Hidden ? null : $"/{item.Game.Slug}/items/{item.Item.Slug}/",
            variant is null || variant.Label == item.Item.Name ? null : VariantLabels.Shown(variant.Label));
    }
}
