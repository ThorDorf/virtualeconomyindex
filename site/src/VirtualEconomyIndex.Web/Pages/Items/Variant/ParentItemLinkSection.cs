using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Items.Variant;

/// <summary>
/// The link to the parent item that playbook 3.3 puts first under the H1. The shared body of <c>WEB-020</c> has no slot
/// between the H1 and the price block, so the link is the first section after the price block (order 300).
/// </summary>
public sealed class ParentItemLinkSection(IStringLocalizer<ParentItemLinkSection> text) : IPageSection<ItemPageContext>
{
    public int Order => 300;

    public string PartialPath => "~/Pages/Items/Variant/_ParentItemLink.cshtml";

    public ValueTask<object?> BuildModelAsync(ItemPageContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (!context.IsVariantPage)
        {
            return ValueTask.FromResult<object?>(null);
        }

        var item = context.Item;
        object model = new ParentItemLinkModel(
            text["VariantOf"].Value,
            item.Item.Name,
            ItemPageBodyBuilder.ItemPath(item.Game.Slug, item.Item.Slug));
        return ValueTask.FromResult<object?>(model);
    }
}

/// <summary>The model of <c>_ParentItemLink.cshtml</c>.</summary>
public sealed record ParentItemLinkModel(string LeadText, string ItemName, string ItemPath);
