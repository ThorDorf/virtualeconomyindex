using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Breadcrumb;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.ChoiceControl;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Components.TradingCard;
using VirtualEconomyIndex.Web.Components.TradingCardBinder;
using VirtualEconomyIndex.Web.Components.TradingCardFan;
using VirtualEconomyIndex.Web.Features.ShareCards;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.ItemList;

namespace VirtualEconomyIndex.Web.Pages.TradingCardLists.List;

/// <summary>
/// <c>/{game}/prices/{list}/</c> and <c>/{game}/movers/gainers/</c> of a card game: cards of all sets in one binder, such as the most valuable ones or the fastest risers.
/// The lists are configuration (<see cref="TradingCardListOptions"/>).
/// </summary>
[OutputCache(PolicyName = OutputCachePolicyNames.ItemList)]
public sealed class TradingCardListModel(
    TradingCardListReader reader,
    IOptions<TradingCardListOptions> options,
    TradingCardFactory tradingCards,
    IPagePatternBuilder pagePatternBuilder,
    IItemListNodeBuilder structuredData,
    IDisplayFormatter formatter,
    IStringLocalizer<TradingCardListModel> text) : PublicPageModel
{
    public StageContent Stage { get; private set; } = null!;

    public IReadOnlyList<TradingCardPocket> Pockets { get; private set; } = [];

    /// <summary>What the list holds and how its prices are made.</summary>
    public IReadOnlyList<string> Notes { get; private set; } = [];

    public string HubPath { get; private set; } = string.Empty;

    public string HubLinkText { get; private set; } = string.Empty;

    public IStringLocalizer<TradingCardListModel> Text => text;

    public async Task<IActionResult> OnGetAsync(string gameSlug, string? listSlug, CancellationToken cancellationToken)
    {
        // The address of the gainers names no list.
        listSlug ??= options.Value.GainersSlugOf(gameSlug);
        if (listSlug is null || await reader.ReadAsync(gameSlug, listSlug, cancellationToken) is not { } list)
        {
            return NotFound();
        }

        var game = list.Game;
        var cards = list.Cards
            .Select(item => (Item: item, Card: tradingCards.Create(
                gameSlug,
                item.AttributesJson,
                item.Sparkline.Select(point => point.Value).ToList(),
                ItemPageBodyBuilder.ItemPath(gameSlug, item.Slug),
                item.Name,
                item.ImageSourceUrl)))
            .Where(entry => entry.Card is not null)
            .ToList();
        if (cards.Count == 0)
        {
            return NotFound();
        }

        object[] values =
        [
            game.ShortName,
            cards.Count.ToString(CultureInfo.InvariantCulture),
            formatter.FormatPrice(cards.Min(entry => entry.Item.ReferencePrice!.Amount)),
            formatter.FormatPrice(cards.Max(entry => entry.Item.ReferencePrice!.Amount)),
        ];
        var updatedAt = cards.Max(entry => entry.Item.ReferencePrice!.ObservedAtUtc);
        var heading = text[listSlug + ".Heading", values].Value;
        Pockets = [.. cards.Select(entry => new TradingCardPocket(entry.Card!, entry.Item.ReferencePrice!.Amount, entry.Item.ChangePercent30Days, Label: entry.Card!.PictureName))];
        Notes = [text[listSlug + ".Note", values].Value, text["NotePrices", values].Value];
        HubPath = "/" + gameSlug + "/";
        HubLinkText = text["HubLink", values].Value;

        this.SetPageType(WebPageTypes.ItemList);
        this.SetGame(gameSlug, game.Identifier);
        Metadata.Title = pagePatternBuilder.FinishHandWrittenTitle(text[listSlug + ".PageTitle", values].Value);
        Metadata.Description = text[listSlug + ".PageDescription", values].Value;
        Metadata.CanonicalPath = options.Value.PathOf(gameSlug, listSlug);
        Metadata.IndexState = IndexState.Indexable;
        Metadata.ContentModifiedAtUtc = updatedAt;
        Metadata.CacheTags.Add(CacheTags.Catalogue(game.Identifier));
        Metadata.Breadcrumb =
        [
            new BreadcrumbEntry(text["BreadcrumbHome"].Value, "/"),
            new BreadcrumbEntry(game.Name, HubPath),
            new BreadcrumbEntry(text[listSlug + ".Choice", values].Value, null),
        ];
        foreach (var node in structuredData.Build(Metadata, heading, cards.Count, [.. cards.Select(entry => new ItemListEntry(entry.Item.Name, entry.Card!.Url!))]))
        {
            Metadata.StructuredData.Add(node);
        }

        Stage = BuildStage(gameSlug, listSlug, heading, text[listSlug + ".Introduction", values].Value, updatedAt, cards[0].Item, [.. cards.Select(entry => entry.Card!)]);
        Metadata.OpenGraph.Card = new PageShareCard(heading, cards.Select(entry => formatter.Priced(entry.Item.ImageSourceUrl, entry.Item.ReferencePrice!.Amount)));
        return Page();
    }

    private StageContent BuildStage(
        string gameSlug, string listSlug, string heading, string introduction, DateTime updatedAt, ItemListItemReadModel first, IReadOnlyList<TradingCardContent> cards) => new(
            heading,
            Lead: introduction,
            Tint: cards[0].Look.Hue,
            Number: formatter.FormatPrice(first.ReferencePrice!.Amount),
            ChangePercent: first.ChangePercent30Days,
            ChangeWindow: text["StageWindow"].Value,
            Note: first.Name,
            UpdatedAt: new DateTimeOffset(DateTime.SpecifyKind(updatedAt, DateTimeKind.Utc)),
            Points: first.Sparkline.Select(point => new ChartPoint(point.Date, point.Value)).ToList(),
            PointFormat: StageNumberFormat.Dollars,
            Choices: [.. options.Value.SlugsOf(gameSlug).Select(slug => new ChoiceItem(text[slug + ".Choice"].Value, options.Value.PathOf(gameSlug, slug), slug == listSlug))],
            ChoicesLabel: text["ChoicesLabel"].Value,
            ActionText: text["StageAction"].Value,
            ActionUrl: cards[0].Url,
            Trail: Metadata.Breadcrumb.Select(entry => new BreadcrumbItem(entry.Text, entry.Path)).ToList(),
            Cards: [.. cards.Take(TradingCardFanViewComponent.MaximumCardCount)]);
}
