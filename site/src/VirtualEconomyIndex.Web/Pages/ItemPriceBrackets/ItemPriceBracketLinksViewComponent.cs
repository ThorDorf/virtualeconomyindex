using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Components.ChoiceControl;

namespace VirtualEconomyIndex.Web.Pages.ItemPriceBrackets;

/// <summary>The links from the list of a weapon to its lists within a budget. Prints nothing for a weapon without.</summary>
public sealed class ItemPriceBracketLinksViewComponent(
    ItemPriceBracketReader reader, ItemPriceBracketNames names, IOptions<ItemPriceBracketOptions> options) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync(string gameSlug, string categoryPath)
    {
        ArgumentNullException.ThrowIfNull(gameSlug);
        ArgumentNullException.ThrowIfNull(categoryPath);

        var links = new List<ChoiceItem>();
        foreach (var listSlug in options.Value.SlugsOf(gameSlug, categoryPath))
        {
            if (await reader.ReadAsync(gameSlug, listSlug, HttpContext.RequestAborted) is { } list)
            {
                links.Add(new ChoiceItem(names.ChoiceOf(list.Definition), ItemPriceBracketOptions.PathOf(gameSlug, listSlug)));
            }
        }

        // The explicit path: the Razor Pages view search does not look beside the class by itself.
        return links.Count == 0 ? Content(string.Empty) : View("/Pages/ItemPriceBrackets/_ItemPriceBracketLinks.cshtml", links);
    }
}
