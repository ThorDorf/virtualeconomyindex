using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Features.Embeds;

/// <summary>"Use this chart" on an item page: the frame of the version the page shows.</summary>
public sealed class ItemEmbedSection(EmbedLinks links, EmbedCitation citation, IStringLocalizer<EmbedModule> text) : IPageSection<ItemPageContext>
{
    public int Order => 1330;

    public string PartialPath => EmbedCitation.PartialPath;

    public ValueTask<object?> BuildModelAsync(ItemPageContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (!links.IsEnabled || context.Item.IndexState == IndexState.Hidden || context.SelectedVariant is not { ReferencePrice: { } price } variant)
        {
            return ValueTask.FromResult<object?>(null);
        }

        var item = context.Item;
        var isDefault = variant.Identifier == item.DefaultVariantIdentifier;
        var frame = EmbedLinks.ItemFrame(item.Game.Slug, item.Item.Slug, isDefault ? null : variant.Slug);
        var page = ItemPageBodyBuilder.ItemPath(item.Game.Slug, item.Item.Slug);
        var name = item.Variants.Count > 1 ? text["NameWithVersion", item.Item.Name, variant.Label].Value : item.Item.Name;
        return ValueTask.FromResult<object?>(new EmbedOfferModel(frame, links.Snippet(frame, page, text["GraphTitle", name].Value), citation.OfPrice(name, price, page)));
    }
}
