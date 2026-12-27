using System.Globalization;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Components.Breadcrumb;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.ItemGraphTile;
using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Features.Accounts.SavedWatchlist;
using VirtualEconomyIndex.Web.Features.Images;

namespace VirtualEconomyIndex.Web.Pages.Account.Watchlist;

/// <summary>Turns the watched items into the stage of the largest move and the tiles of the others.</summary>
public sealed class WatchlistViewBuilder(
    IDisplayFormatter formatter,
    IItemPictureColour pictureColour,
    IStringLocalizer<IndexModel> text,
    IOptions<WatchlistOptions> options,
    TimeProvider timeProvider)
{
    private const string Bar = " | ";

    private static readonly string DollarCode = Domain.Pricing.CurrencyCode.UnitedStatesDollar.Value;

    /// <param name="items">The items found.</param>
    /// <param name="entries">The list, to tell how many there are of each and which have no page any more.</param>
    public WatchlistView Build(IReadOnlyList<WatchedItemReadModel> items, IReadOnlyList<SavedWatchlistEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(entries);

        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var missing = entries
            .Select(entry => entry.Path)
            .Except(items.Select(item => item.Path), StringComparer.Ordinal)
            .Select(path => new MissingWatchedItem(path, NameFromAddress(path)))
            .ToList();
        var owned = FindOwned(items, entries);
        var ownedThings = owned.Select(entry => (entry.Item.PagePath, entry.Item.VariantIdentifier)).ToHashSet();
        var followed = items
            // The default version can be on the list under both of its addresses.
            .DistinctBy(item => (item.PagePath, item.VariantIdentifier))
            .Where(item => !ownedThings.Contains((item.PagePath, item.VariantIdentifier)))
            .OrderBy(item => item.Price is null)
            .ThenByDescending(item => item.IsPriceCurrent)
            .ThenByDescending(item => Math.Abs(item.ChangePercent24Hours ?? 0m))
            .ThenBy(item => item.ItemName, StringComparer.Ordinal)
            .ToList();
        if (owned.Count > 0)
        {
            var tiles = owned.Select(entry => BuildTile(entry.Item, today, entry.Quantity, entry.Value)).ToList();
            return new WatchlistView(
                null,
                null,
                BuildTotalStages(Total(owned, today)),
                tiles.Take(options.Value.OwnedTileCount).ToList(),
                // A row has no price of its own, so it says the value of one piece as well.
                tiles.Skip(options.Value.OwnedTileCount).Select(tile => tile with { ValueText = tile.ValueText ?? tile.Tile.ValueText }).ToList(),
                followed.Select(item => BuildTile(item, today)).ToList(),
                missing);
        }

        return followed.Count == 0
            ? new WatchlistView(BuildEmptyStage(text), null, [], [], [], [], missing)
            : new WatchlistView(
                BuildStage(followed[0], today, isOnlyItem: followed.Count == 1),
                BuildTile(followed[0], today),
                [],
                [],
                [],
                followed.Skip(1).Select(item => BuildTile(item, today)).ToList(),
                missing);
    }

    /// <summary>What the list is worth, one amount for each currency, such as "$31.65"; empty when nothing on it is owned or has a price.</summary>
    public IReadOnlyList<string> BuildTotalTexts(IReadOnlyList<WatchedItemReadModel> items, IReadOnlyList<SavedWatchlistEntry> entries) =>
        [.. Total(FindOwned(items, entries), DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime)).Select(total => formatter.FormatPrice(total.Value, total.CurrencyCode))];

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

    /// <summary>The owned items, the most valuable first within dollars, then within each currency of a game.</summary>
    private static List<OwnedItem> FindOwned(IReadOnlyList<WatchedItemReadModel> items, IReadOnlyList<SavedWatchlistEntry> entries)
    {
        var quantities = entries.Where(entry => entry.Quantity is not null).ToDictionary(entry => entry.Path, entry => entry.Quantity!.Value, StringComparer.Ordinal);
        return items
            .Where(item => quantities.ContainsKey(item.Path))
            .DistinctBy(item => (item.PagePath, item.VariantIdentifier))
            .Select(item => new OwnedItem(item, quantities[item.Path]))
            .OrderByDescending(owned => owned.Item.CurrencyCode == DollarCode)
            .ThenBy(owned => owned.Item.CurrencyCode, StringComparer.Ordinal)
            .ThenByDescending(owned => owned.Value ?? 0m)
            .ThenBy(owned => owned.Item.ItemName, StringComparer.Ordinal)
            .ToList();
    }

    private IReadOnlyList<OwnedTotal> Total(IReadOnlyList<OwnedItem> owned, DateOnly today) =>
        OwnedTotal.Create(owned, today, options.Value.MinimumKnownPercent, DollarCode);

    private List<StageContent> BuildTotalStages(IReadOnlyList<OwnedTotal> totals)
    {
        // Every owned item is without a price: the page still says what it is about.
        if (totals.Count == 0)
        {
            return [new StageContent(text["OwnedHeading"].Value, Lead: text["NoPrice"].Value, Trail: BuildTrail(text))];
        }

        return totals.Select((total, index) =>
        {
            var best = total.Items[0].Item;
            var games = total.Items.Select(owned => owned.Item.GameSlug).Distinct(StringComparer.Ordinal).Count();
            var isDollars = total.CurrencyCode == DollarCode;

            // Runes and orbs come in millions; there the number of kinds says more than that of pieces.
            var isCounted = isDollars || total.Items.Count == 1;
            var pieces = isCounted ? total.Items.Sum(owned => owned.Quantity) : total.Items.Count;
            return new StageContent(
                Name: index == 0 ? text["OwnedHeading"].Value : isDollars ? text["OwnedDollars"].Value : best.GameName,
                Kind: index == 0 && games == 1 ? best.GameName : null,
                Lead: BuildTotalLead(total),
                ImageKey: best.ImageSourceUrl,
                ImageAlternativeText: best.ItemName,
                Tint: pictureColour.GetHueStep(best.ImageSourceUrl, best.GameSlug),
                Number: formatter.FormatPrice(total.Value, total.CurrencyCode),
                Note: games > 1 ? text["OwnedNoteGames", Count(pieces), games].Value : text[pieces == 1m ? "OwnedNoteOne" : isCounted ? "OwnedNote" : "OwnedNoteKinds", Count(pieces)].Value,
                Points: total.Points,
                PointFormat: FormatOf(formatter.FormatPrice(0m, total.CurrencyCode)),
                Trail: index == 0 ? BuildTrail(text) : null)
            {
                HasSmallKind = true,
            };
        }).ToList();
    }

    private string? BuildTotalLead(OwnedTotal total)
    {
        if (total.Change is not { } change)
        {
            return null;
        }

        var amount = formatter.FormatPrice(Math.Abs(change), total.CurrencyCode);
        return amount == formatter.FormatPrice(0m, total.CurrencyCode)
            ? text["OwnedUnchanged"].Value
            : text[change > 0m ? "OwnedUp" : "OwnedDown", amount, WithoutSign(total.ChangePercent ?? 0m)].Value;
    }

    private static string Count(decimal number) => number.ToString("#,##0", CultureInfo.InvariantCulture);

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

    private WatchlistTile BuildTile(WatchedItemReadModel item, DateOnly today, decimal? quantity = null, decimal? value = null)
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
            item.ChangePercentSinceAdded is null ? null : ChangeText(item.ChangePercentSinceAdded.Value),
            quantity,
            value is { } worth && quantity > 1m ? formatter.FormatPrice(worth, item.CurrencyCode) : null);
    }

    /// <summary>The daily closes and, as the last point, the price now, so that the line ends where the number says.</summary>
    internal static List<ChartPoint> BuildPoints(WatchedItemReadModel item, DateOnly today)
    {
        var points = item.Closes.Select(close => new ChartPoint(close.Date, close.Value)).ToList();
        if (item.Price is { } price)
        {
            points.Add(new ChartPoint(today, price));
        }

        return points;
    }

    /// <summary>A version opens on the page of its item, which is always served; the page of the version may not be (decision URL-2).</summary>
    internal static string PageUrl(WatchedItemReadModel item) =>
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
