using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Breadcrumb;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;

namespace VirtualEconomyIndex.Web.Pages.Roblox;

/// <summary><c>/roblox/limiteds/{item}/</c>: the cheapest offer for one limited item, and what players paid for it before.</summary>
[OutputCache(PolicyName = OutputCachePolicyNames.Tool)]
public sealed class RobloxItemModel(
    RobloxPriceStore store,
    IOptions<RobloxOptions> options,
    IPagePatternBuilder pagePatternBuilder,
    IWebPageNodeBuilder webPageNodeBuilder,
    IDisplayFormatter formatter,
    IItemPictureColour pictureColour,
    IStringLocalizer<RobloxItemModel> text) : PublicPageModel
{
    private const int NearShown = 6;
    private const int CloseWithinPercent = 3;

    public IStringLocalizer<RobloxItemModel> Text => text;

    public StageContent Stage { get; private set; } = null!;

    public RobloxSalesGraph? Graph { get; private set; }

    /// <summary>What the graph says, as its heading.</summary>
    public string Finding { get; private set; } = string.Empty;

    public IReadOnlyList<RobloxTile> Near { get; private set; } = [];

    public IActionResult OnGet(string slug)
    {
        var limited = store.Items.Where(candidate => candidate.Kind == RobloxItemKinds.Limited).ToList();
        if (limited.Find(candidate => candidate.Slug == slug) is not { } item)
        {
            return NotFound();
        }

        Graph = RobloxSalesGraph.Create(item.Sales);
        Finding = FindingOf(item);
        var compared = item.Price ?? (item.Sales.Count > 0 ? item.Sales[^1].Price : 0);
        Near = [.. limited
            .Where(other => other.Price is not null && other.Id != item.Id)
            .OrderBy(other => Math.Abs(Math.Log((double)other.Price!.Value / Math.Max(1, compared))))
            .Take(NearShown)
            .Select(other => new RobloxTile(other.Name, other.Path, other.Picture, text["Robux", RobloxItem.Robux(other.Price!.Value)].Value, [text["About", formatter.FormatRobuxInDollars(other.Price.Value, options.Value)].Value]))];
        FillMetadata(item);
        Stage = new StageContent(
            item.Name,
            ImageKey: item.Picture,
            Tint: item.Picture is null ? null : pictureColour.GetHueStep(item.Picture),
            Number: item.Price is { } price ? RobloxItem.Robux(price) : null,
            Unit: item.Price is null ? null : text["Unit"].Value,
            Note: item.Price is { } offered ? text["Note", formatter.FormatRobuxInDollars(offered, options.Value)].Value : text["NoOffer"].Value,
            UpdatedAt: new DateTimeOffset(DateTime.SpecifyKind(item.ReadAtUtc, DateTimeKind.Utc)),
            Points: [.. item.Days.Select(day => new ChartPoint(day.Date, day.Price))],
            PointFormat: new StageNumberFormat(string.Empty, 0, " Robux"),
            Trail: [.. Metadata.Breadcrumb.Select(entry => new BreadcrumbItem(entry.Text, entry.Path))]);
        return Page();
    }

    private string FindingOf(RobloxItem item)
    {
        if (item.Price is not { } price || item.Sales.Count == 0)
        {
            return text["SalesHeading"].Value;
        }

        var percent = (int)Math.Round(((decimal)price / item.Sales[^1].Price * 100m) - 100m);
        return Math.Abs(percent) <= CloseWithinPercent
            ? text["EqualHeading"].Value
            : text[percent > 0 ? "HigherHeading" : "LowerHeading", Math.Abs(percent).ToString("N0", CultureInfo.InvariantCulture)].Value;
    }

    private void FillMetadata(RobloxItem item)
    {
        this.SetPageType(RobloxModel.PageType);
        Metadata.Title = pagePatternBuilder.FinishHandWrittenTitle(text["PageTitle", item.Name].Value);
        var price = item.Price ?? (item.Sales.Count > 0 ? item.Sales[^1].Price : 0);
        Metadata.Description = text["PageDescription", item.Name, RobloxItem.Robux(price), formatter.FormatRobuxInDollars(price, options.Value), Graph?.FirstMonth ?? string.Empty, Graph?.LastMonth ?? string.Empty].Value;
        Metadata.CanonicalPath = item.Path;
        Metadata.IndexState = item.Price is not null && Graph is not null ? IndexState.Indexable : IndexState.NoIndex;
        Metadata.ContentModifiedAtUtc = item.ReadAtUtc;
        Metadata.Breadcrumb = [new BreadcrumbEntry(text["BreadcrumbHome"].Value, "/"), new BreadcrumbEntry(text["Roblox"].Value, RobloxModel.PagePath), new BreadcrumbEntry(item.Name, null)];
        Metadata.StructuredData.Add(webPageNodeBuilder.Build(Metadata));
        Metadata.OpenGraph.Card = new PageShareCard(item.Name, [new PageShareCardTile(item.Picture, text["Robux", RobloxItem.Robux(price)].Value)]);
    }
}
