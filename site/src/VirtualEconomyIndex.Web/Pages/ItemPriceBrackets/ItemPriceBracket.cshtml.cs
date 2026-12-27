using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Breadcrumb;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.ChoiceControl;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.ItemGrid;
using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Features.ShareCards;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.ItemList;

namespace VirtualEconomyIndex.Web.Pages.ItemPriceBrackets;

/// <summary>
/// <c>/{game}/prices/{list}/</c>: the best items of a weapon within a budget, or its cheapest ones (owner decision of 2026-12-23,
/// <c>docs/01-decisions.md</c> section 5). The lists are configuration (<see cref="ItemPriceBracketOptions"/>).
/// </summary>
[OutputCache(PolicyName = OutputCachePolicyNames.ItemList)]
public sealed class ItemPriceBracketModel(
    ItemPriceBracketReader reader,
    ItemPriceBracketNames names,
    IOptions<ItemPriceBracketOptions> options,
    IPagePatternBuilder pagePatternBuilder,
    IItemListNodeBuilder structuredData,
    IItemPictureColour pictureColour,
    IDisplayFormatter formatter,
    IStringLocalizer<ItemPriceBracketModel> text) : PublicPageModel
{
    public StageContent Stage { get; private set; } = null!;

    public IReadOnlyList<ItemGridEntry> Cards { get; private set; } = [];

    /// <summary>The list of all items of the weapon.</summary>
    public string CategoryListPath { get; private set; } = string.Empty;

    public string CategoryLinkText { get; private set; } = string.Empty;

    public IStringLocalizer<ItemPriceBracketModel> Text => text;

    public async Task<IActionResult> OnGetAsync(string gameSlug, string listSlug, CancellationToken cancellationToken)
    {
        if (await reader.ReadAsync(gameSlug, listSlug, cancellationToken) is not { } list)
        {
            return NotFound();
        }

        var prices = list.Items.Select(item => item.ReferencePrice!.Amount).ToList();
        object[] figures =
        [
            list.Items.Count.ToString(CultureInfo.InvariantCulture),
            formatter.FormatPrice(prices.Min()),
            formatter.FormatPrice(prices.Max()),
            list.Game.ShortName,
        ];
        var heading = names.HeadingOf(list);
        var updatedAt = list.Items.Max(item => item.ReferencePrice!.ObservedAtUtc);
        CategoryListPath = $"/{gameSlug}/{list.Category.Path}/";
        CategoryLinkText = names.Write(list, "CategoryLink");
        Cards =
        [
            .. list.Items.Select(item => new ItemGridEntry(
                item.Name,
                ItemPageBodyBuilder.ItemPath(gameSlug, item.Slug),
                item.ImageSourceUrl,
                item.ReferencePrice!.Amount,
                item.ChangePercent30Days,
                text["CardWindow"].Value,
                ItemPageBodyBuilder.ParseRarity(item.RarityName))),
        ];

        this.SetPageType(WebPageTypes.ItemList);
        this.SetGame(gameSlug, list.Game.Identifier);
        Metadata.Title = pagePatternBuilder.FinishHandWrittenTitle(names.Write(list, "PageTitle", figures));
        Metadata.Description = names.Write(list, "PageDescription", figures);
        Metadata.CanonicalPath = ItemPriceBracketOptions.PathOf(gameSlug, listSlug);
        Metadata.IndexState = IndexState.Indexable;
        Metadata.ContentModifiedAtUtc = updatedAt;
        Metadata.CacheTags.Add(CacheTags.Catalogue(list.Game.Identifier));
        Metadata.Breadcrumb =
        [
            new BreadcrumbEntry(text["BreadcrumbHome"].Value, "/"),
            new BreadcrumbEntry(list.Game.Name, $"/{gameSlug}/"),
            new BreadcrumbEntry(list.Category.Name, CategoryListPath),
            new BreadcrumbEntry(names.ChoiceOf(list.Definition), null),
        ];
        foreach (var node in structuredData.Build(Metadata, heading, Cards.Count, [.. Cards.Select(card => new ItemListEntry(card.Name, card.Url!))]))
        {
            Metadata.StructuredData.Add(node);
        }

        var first = list.Items[0];
        Stage = new StageContent(
            heading,
            Lead: names.Write(list, "Introduction", figures),
            ImageKey: first.ImageSourceUrl,
            ImageAlternativeText: first.Name,
            Tint: pictureColour.GetHueStep(first.ImageSourceUrl, gameSlug),
            Number: formatter.FormatPrice(first.ReferencePrice!.Amount),
            ChangePercent: first.ChangePercent30Days,
            ChangeWindow: text["CardWindow"].Value,
            Note: first.Name,
            UpdatedAt: new DateTimeOffset(DateTime.SpecifyKind(updatedAt, DateTimeKind.Utc)),
            Points: first.Sparkline.Select(point => new ChartPoint(point.Date, point.Value)).ToList(),
            PointFormat: StageNumberFormat.Dollars,
            Choices: await ReadChoicesAsync(gameSlug, listSlug, list.Category.Path, cancellationToken),
            ChoicesLabel: text["ChoicesLabel"].Value,
            ActionText: text["StageAction"].Value,
            ActionUrl: Cards[0].Url,
            Trail: Metadata.Breadcrumb.Select(entry => new BreadcrumbItem(entry.Text, entry.Path)).ToList());
        Metadata.OpenGraph.Card = new PageShareCard(heading, formatter.Priced(Cards));
        return Page();
    }

    /// <summary>The lists of the same weapon that have enough items.</summary>
    private async Task<IReadOnlyList<ChoiceItem>> ReadChoicesAsync(string gameSlug, string currentSlug, string categoryPath, CancellationToken cancellationToken)
    {
        var choices = new List<ChoiceItem>();
        foreach (var listSlug in options.Value.SlugsOf(gameSlug, categoryPath))
        {
            if (await reader.ReadAsync(gameSlug, listSlug, cancellationToken) is { } list)
            {
                choices.Add(new ChoiceItem(names.ChoiceOf(list.Definition), ItemPriceBracketOptions.PathOf(gameSlug, listSlug), listSlug == currentSlug));
            }
        }

        return choices;
    }
}
