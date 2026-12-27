using Microsoft.AspNetCore.Mvc;
using VirtualEconomyIndex.Web.Features.Affiliates.EbaySearch;

namespace VirtualEconomyIndex.Web.Components.EbayListLink;

/// <summary>
/// The one link of a set or a list of cards or boxes to the same things on eBay, with the sentence eBay wants beside it. It prints
/// nothing for a game that is not sold there.
/// </summary>
public sealed class EbayListLinkViewComponent(EbaySearchLinkBuilder links) : ViewComponent
{
    /// <param name="gameSlug">The game.</param>
    /// <param name="categoryPath">The path of the list, such as "elite-trainer-boxes".</param>
    /// <param name="name">The name of the set or the kind of box, as printed.</param>
    /// <param name="pageKind">Given on a page that is no list: its kind. Then every card with <paramref name="name"/> on it is searched.</param>
    public IViewComponentResult Invoke(string gameSlug, string categoryPath, string name, string? pageKind = null) =>
        (pageKind is null ? links.BuildForList(gameSlug, categoryPath, name) : links.BuildForName(gameSlug, pageKind, name)) is { } link ? View("/Components/EbayListLink/Default.cshtml", new EbayListLinkModel(name, link)) : Content(string.Empty);
}
