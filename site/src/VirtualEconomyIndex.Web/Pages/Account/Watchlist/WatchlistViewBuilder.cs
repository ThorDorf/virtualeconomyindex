using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Components.Breadcrumb;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.ItemGraphTile;
using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Features.Images;

namespace VirtualEconomyIndex.Web.Pages.Account.Watchlist;

/// <summary>Turns the watched items into the stage of the largest move and the tiles of the others.</summary>
public sealed class WatchlistViewBuilder(
    IDisplayFormatter formatter,
    IItemPictureColour pictureColour,
    IStringLocalizer<IndexModel> text,
    TimeProvider timeProvider)
{
    private const string Bar = " | ";

    /// <param name="items">The items found.</param>
    /// <param name="requestedPaths">The addresses asked for, to tell which have no page any more.</param>
    public WatchlistView Build(IReadOnlyList<WatchedItemReadModel> items, IReadOnlyList<string> requestedPaths)
    {
        ArgumentNullException.ThrowIfNull(items);

        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var sorted = items
            // The default version can be on the list under both of its addresses.
            .DistinctBy(item => (item.PagePath, item.VariantIdentifier))
            .OrderBy(item => item.Price is null)
            .ThenByDescending(item => item.IsPriceCurrent)
            .ThenByDescending(item => Math.Abs(item.ChangePercent24Hours ?? 0m))
            .ThenBy(item => item.ItemName, StringComparer.Ordinal)
            .ToList();
        var missing = requestedPaths
            .Except(items.Select(item => item.Path), StringComparer.Ordinal)
            .Select(path => new MissingWatchedItem(path, NameFromAddress(path)))
            .ToList();
        return sorted.Count == 0
            ? new WatchlistView(BuildEmptyStage(text), null, null, [], missing)
            : new WatchlistView(
                BuildStage(sorted[0], today, isOnlyItem: sorted.Count == 1),
                sorted[0].Path,
                sorted[0].AliasPath,
                sorted.Skip(1).Select(item => BuildTile(item, today)).ToList(),
                missing);
    }

    /// <summary>The items with the largest change since <paramref name="lastVisit"/>, or over 24 hours when it is null or no item has a price of that day.</summary>
    public SinceLastVisitView BuildSince(IReadOnlyList<WatchedItemReadModel> items, DateOnly? lastVisit, int maximumCount)
    {
        ArgumentNullException.ThrowIfNull(items);

        var current = items.Where(item => item.IsPriceCurrent).DistinctBy(item => (item.PagePath, item.VariantIdentifier)).ToList();
        var sinceVisit = lastVisit is not null && current.Exists(item => item.ChangePercentSinceAdded is not null);
        return new SinceLastVisitView(
            sinceVisit ? text["SinceVisit", ShortDate(lastVisit!.Value)].Value : text["Window24HoursHeading"].Value,
            [
                .. current
                    .Select(item => (Item: item, Change: sinceVisit ? item.ChangePercentSinceAdded : item.ChangePercent24Hours))
                    .OrderByDescending(entry => Math.Abs(entry.Change ?? 0m))
                    .ThenBy(entry => entry.Item.ItemName, StringComparer.Ordinal)
                    .Take(maximumCount)
                    .Select(entry => new SinceLastVisitItem(
                        entry.Item.ItemName,
                        PageUrl(entry.Item),
                        entry.Item.ImageSourceUrl,
                        pictureColour.GetHueStep(entry.Item.ImageSourceUrl, entry.Item.GameSlug),
                        entry.Change is { } change && formatter.GetChangeDirection(change) is ChangeDirection.Gain or ChangeDirection.Loss
                            ? ChangeText(entry.Change.Value)
                            : formatter.FormatCompactPrice(entry.Item.Price!.Value, entry.Item.CurrencyCode))),
            ]);
    }

    /// <summary>The opening of the page while there is nothing to show: what the star does.</summary>
    public static StageContent BuildEmptyStage(IStringLocalizer<IndexModel> text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return new StageContent(text["Heading"].Value, Lead: text["EmptyLead"].Value, Trail: BuildTrail(text));
    }

    private static BreadcrumbItem[] BuildTrail(IStringLocalizer<IndexModel> text) =>
        [new BreadcrumbItem(text["BreadcrumbHome"].Value, "/"), new BreadcrumbItem(text["Heading"].Value, null)];

    /// <summary>How the line prints a value of the currency, taken from how the formatter prints nothing of it: "$0.00", "0 gp".</summary>
    internal static StageNumberFormat FormatOf(string zero)
    {
        var first = zero.IndexOf('0', StringComparison.Ordinal);
        var last = zero.LastIndexOf('0');
        var point = zero.IndexOf('.', StringComparison.Ordinal);
        return new StageNumberFormat(zero[..first], point < 0 ? 0 : last - point, zero[(last + 1)..]);
    }

    /// <summary>"/cs2/items/gone-forever/field-tested/" is "Gone forever, field tested": the catalogue no longer knows the name.</summary>
    internal static string NameFromAddress(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        // The game and the kind of page come first; the item and, for one version, the version follow.
        var words = string.Join(", ", path.Trim('/').Split('/').Skip(2)).Replace('-', ' ');
        return words.Length == 0 ? path : char.ToUpperInvariant(words[0]) + words[1..];
    }

    private StageContent BuildStage(WatchedItemReadModel item, DateOnly today, bool isOnlyItem)
    {
        var bar = item.ItemName.IndexOf(Bar, StringComparison.Ordinal);
        var points = BuildPoints(item, today);
        return new StageContent(
            Name: bar > 0 ? item.ItemName[(bar + Bar.Length)..] : item.ItemName,
            Kind: bar > 0 ? item.ItemName[..bar].TrimStart('★', ' ') : null,
            Lead: BuildLead(item, isOnlyItem),
            ImageKey: item.ImageSourceUrl,
            ImageAlternativeText: item.ItemName,
            Tint: pictureColour.GetHueStep(item.ImageSourceUrl, item.GameSlug),
            Number: item.Price is null ? null : formatter.FormatPrice(item.Price, item.CurrencyCode),
            Note: BuildNote(item),
            UpdatedAt: item is { IsPriceCurrent: true, PriceCalculatedAtUtc: { } calculated } ? new DateTimeOffset(calculated) : null,
            Points: points,
            PointFormat: FormatOf(formatter.FormatPrice(0m, item.CurrencyCode)),
            ActionText: text["StageAction"].Value,
            ActionUrl: PageUrl(item),
            Trail: BuildTrail(text));
    }

    private string BuildNote(WatchedItemReadModel item)
    {
        var note = item switch
        {
            { PriceCalculatedAtUtc: null } => text["NoPrice"].Value,
            { IsPriceCurrent: false } => text["LastKnownPrice", formatter.FormatDate(new DateTimeOffset(item.PriceCalculatedAtUtc.Value))].Value,
            _ => text["PriceBasis"].Value,
        };
        return item.VersionLabel is null ? note : text["NameWithVersion", note, item.VersionLabel].Value;
    }

    private string? BuildLead(WatchedItemReadModel item, bool isOnlyItem)
    {
        var sentences = new List<string>();
        if (item.ChangePercent24Hours is { } change)
        {
            sentences.Add(formatter.GetChangeDirection(change) switch
            {
                ChangeDirection.Gain => text[isOnlyItem ? "LeadUpOnly" : "LeadUp", WithoutSign(change)].Value,
                ChangeDirection.Loss => text[isOnlyItem ? "LeadDownOnly" : "LeadDown", WithoutSign(change)].Value,
                _ => text[isOnlyItem ? "LeadUnchangedOnly" : "LeadUnchanged"].Value,
            });
        }

        if (item.ChangePercentSinceAdded is { } since)
        {
            sentences.Add(text["LeadSince", formatter.FormatChangePercent(since), ShortDate(item.AddedOn)].Value);
        }

        return sentences.Count == 0 ? null : string.Join(' ', sentences);
    }

    private WatchlistTile BuildTile(WatchedItemReadModel item, DateOnly today)
    {
        var points = BuildPoints(item, today);
        return new WatchlistTile(
            item.Path,
            item.AliasPath,
            item.VersionLabel is null ? item.ItemName : text["NameWithVersion", item.ItemName, item.VersionLabel].Value,
            new ItemGraphTileContent(
                item.ItemName,
                PageUrl(item),
                item.ImageSourceUrl,
                pictureColour.GetHueStep(item.ImageSourceUrl, item.GameSlug),
                item.Price,
                PeriodChange.Over(points)?.Percent,
                points.Select(point => point.Value).ToList())
            {
                ValueText = item.Price is null ? null : formatter.FormatPrice(item.Price, item.CurrencyCode),
            },
            item.VersionLabel,
            item.ChangePercent24Hours is { } change && formatter.GetChangeDirection(change) is ChangeDirection.Gain or ChangeDirection.Loss ? ChangeText(item.ChangePercent24Hours.Value) : null,
            item.AddedOn >= today ? text["AddedToday"].Value : text[item.ChangePercentSinceAdded is null ? "Added" : "Since", ShortDate(item.AddedOn)].Value,
            item.ChangePercentSinceAdded is null ? null : ChangeText(item.ChangePercentSinceAdded.Value));
    }

    /// <summary>The daily closes and, as the last point, the price now, so that the line ends where the number says.</summary>
    private static List<ChartPoint> BuildPoints(WatchedItemReadModel item, DateOnly today)
    {
        var points = item.Closes.Select(close => new ChartPoint(close.Date, close.Value)).ToList();
        if (item.Price is { } price)
        {
            points.Add(new ChartPoint(today, price));
        }

        return points;
    }

    /// <summary>A version opens on the page of its item, which is always served; the page of the version may not be (decision URL-2).</summary>
    private static string PageUrl(WatchedItemReadModel item) =>
        item.VersionSlug is null ? item.PagePath : item.PagePath + "?variant=" + item.VersionSlug;

    private string WithoutSign(decimal change) => formatter.FormatChangePercent(Math.Abs(change)).TrimStart('+');

    /// <summary>Ink with an arrow, as on the tiles (decision TECH-15).</summary>
    private string ChangeText(decimal change) => formatter.GetChangeDirection(change) switch
    {
        ChangeDirection.Gain => "▲ ",
        ChangeDirection.Loss => "▼ ",
        _ => string.Empty,
    } + formatter.FormatChangePercent(change);

    private string ShortDate(DateOnly date) =>
        formatter.FormatAxisDate(new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero));
}
