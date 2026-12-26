using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.OutputCaching;
using VirtualEconomyIndex.Web.Components.Breadcrumb;
using VirtualEconomyIndex.Web.Pages.Games.CurrencyExchange;
using VirtualEconomyIndex.Web.Pages.TradingCardSets;
using VirtualEconomyIndex.Web.Seo;

namespace VirtualEconomyIndex.Web.Pages.ItemLists.List;

/// <summary><c>/{game}/{category}/</c>. A set of cards whose every card is known has a page of its own look; its filtered and sorted addresses stay lists.</summary>
[OutputCache(PolicyName = OutputCachePolicyNames.ItemList)]
public sealed class CategoryListModel(ItemListPageServices services, TradingCardSetPageBuilder cardSets, CurrencyExchangeBuilder exchanges) : ItemListPageModelBase(services)
{
    private readonly ItemListPageServices services = services;

    /// <summary>The complete set, or null for every other list.</summary>
    public TradingCardSetPage? CardSet { get; private set; }

    /// <summary>The currency exchange above a list of currencies, or null for every other list.</summary>
    public CurrencyExchangeModel? Exchange { get; private set; }

    public async Task<IActionResult> OnGetAsync(string gameSlug, string categorySlug, CancellationToken cancellationToken)
    {
        var result = await HandleAsync(gameSlug, categorySlug, cancellationToken);
        if (result is PageResult && IsWholeList())
        {
            Exchange = await exchanges.BuildAsync(gameSlug, categorySlug, Body.Heading, TrailOfPage(), Request.Query, cancellationToken);
        }

        if (Exchange is not null)
        {
            Metadata.Title = services.Patterns.FinishHandWrittenTitle(exchanges.TitleOf(Exchange));
            Metadata.Description = exchanges.DescriptionOf(Exchange);
        }

        if (result is not PageResult || !services.TradingCards.DrawsCardsOf(gameSlug) || !IsWholeList())
        {
            return result;
        }

        CardSet = await cardSets.BuildAsync(
            gameSlug,
            categorySlug,
            Request.Query[TradingCardSetPageBuilder.OrderParameter] == TradingCardSetPageBuilder.NumberOrder,
            TrailOfPage(),
            cancellationToken);
        if (CardSet is not null)
        {
            Metadata.Title = services.Patterns.FinishHandWrittenTitle(CardSet.Title);
            Metadata.OpenGraph.Card = CardSet.ShareCard;
            Metadata.Description = CardSet.Description;
        }

        return result;
    }

    private BreadcrumbItem[] TrailOfPage() => [.. Metadata.Breadcrumb.Select(entry => new BreadcrumbItem(entry.Text, entry.Path))];

    private bool IsWholeList() => Body.Request is { IsFiltered: false, PageNumber: 1, ShowAllColumns: false }
        && Body.Request.Sort == ItemListSortChoice.Default;
}
