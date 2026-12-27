using System.Globalization;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Indexes;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.PictureNavigation;
using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Features.PublicData.ChartSeries;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Items.PriceHistory;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Items.Comparison;

/// <summary>
/// "Compare with" (task WEB-075): the price of the item beside that of a related item, its case or an index, both lines from
/// 0 percent. The choices are pictures and plain links; the bare page already draws the first one. The section is left out for
/// an item without a current price, without history or without anything to compare with.
/// </summary>
public sealed class ItemComparisonSection(
    IComparisonItemQuery comparisonItemQuery,
    IPriceHistoryQuery priceHistoryQuery,
    IIndexListQuery indexListQuery,
    IIndexValuesQuery indexValuesQuery,
    IDisplayFormatter formatter,
    IStringLocalizer<ItemComparisonSection> text,
    IOptions<ItemComparisonOptions> options,
    IOptions<ItemPriceHistoryOptions> historyOptions,
    TimeProvider timeProvider) : IPageSection<ItemPageContext>
{
    /// <summary>Before the slug of an index in the <c>compare</c> parameter. A slug has no full stop, so no item is meant.</summary>
    public const string IndexPrefix = "index.";

    /// <summary>The place of the section on the page, for links.</summary>
    public const string Anchor = "comparison";

    private const int MaximumParameterLength = 200;

    /// <summary>The nearest relation first: another AK-47 says more beside an AK-47 than another item of its collection.</summary>
    private static readonly ItemPageRelatedItemGroup[] GroupOrder =
        [ItemPageRelatedItemGroup.SameKind, ItemPageRelatedItemGroup.MaterialOrProduct, ItemPageRelatedItemGroup.SameCategory, ItemPageRelatedItemGroup.SimilarName, ItemPageRelatedItemGroup.SameCollection, ItemPageRelatedItemGroup.NearestPrice];

    public int Order => 560;

    public string PartialPath => "~/Pages/Items/Comparison/_ItemComparison.cshtml";

    public async ValueTask<object?> BuildModelAsync(ItemPageContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        // Only for an address that asks for a comparison; the page itself leads to other items by their price.
        if (context.Compare is null || context.SelectedVariant is not { ReferencePrice: not null } variant || !ItemHistoryRanges.TryGetDays(context.Range, historyOptions.Value.MaximumDays, out var days))
        {
            return null;
        }

        var window = ChartSeriesWindow.Create(timeProvider.GetUtcNow().UtcDateTime, days);
        var own = await ReadHistoryAsync(variant.Identifier, window, cancellationToken);
        if (!PeriodChange.IsLine(own))
        {
            return null;
        }

        var item = context.Item;
        var indexes = await ReadIndexesAsync(context, window, cancellationToken);
        var choices = await BuildChoicesAsync(item, indexes, window, cancellationToken);
        var asked = context.Compare;
        Partner? partner = null;
        PairedLines? lines = null;
        if (asked is not null)
        {
            partner = await FindPartnerAsync(item, asked, choices, indexes, window, cancellationToken);
            lines = partner is null ? null : Pair(own, partner.Points);
        }
        else
        {
            // Days without a price in the history can still leave a choice without a line; it is no choice then.
            while (lines is null && choices.Count > 0)
            {
                partner = await FindPartnerAsync(item, choices[0].Value, choices, indexes, window, cancellationToken);
                lines = partner is null ? null : Pair(own, partner.Points);
                if (lines is null)
                {
                    choices.RemoveAt(0);
                }
            }
        }

        // What the address asks for stands first, where a phone shows it.
        if (partner is not null && choices.FirstOrDefault()?.Value != partner.Value)
        {
            choices.RemoveAll(choice => choice.Value == partner.Value);
            choices.Insert(0, new Choice(partner.Value, partner.Name, partner.ImageKey));
        }

        if (choices.Count == 0)
        {
            return null;
        }

        var ownName = item.Variants.Count > 1 && VariantLabels.Shown(variant.Label) is { } label ? text["NameWithVariant", item.Item.Name, label].Value : item.Item.Name;
        var chart = lines is null ? null : BuildChart(item.Item.Name, ownName, partner!, lines);
        return new ItemComparisonModel(
            choices
                .Take(options.Value.MaximumChoices)
                .Select(choice => new PictureNavigationItem(
                    choice.Name,
                    ItemPageBodyBuilder.SamePagePath(context, context.Range, choice.Value) + "#" + Anchor,
                    choice.ImageKey,
                    choice.Value == partner?.Value,
                    indexes.FirstOrDefault(index => index.Value == choice.Value)?.Points.Select(point => point.Value).ToList(),
                    "nofollow"))
                .ToList(),
            chart?.Summary ?? (partner is null ? text["NotFound"].Value : text["NoHistory", partner.Name].Value),
            chart);
    }

    /// <summary>One related item, the case, an index and then more related items, a different kind of relation each time; only what has a line to draw.</summary>
    private async Task<List<Choice>> BuildChoicesAsync(ItemPageReadModel item, IReadOnlyList<Partner> indexes, ChartSeriesWindow window, CancellationToken cancellationToken)
    {
        var related = item.RelatedItems
            .Where(candidate => candidate.ReferencePrice is not null)
            .GroupBy(candidate => candidate.Group)
            .SelectMany(group => group.Select((candidate, position) => (Candidate: candidate, Position: position)))
            .OrderBy(entry => entry.Position)
            .ThenBy(entry => Array.IndexOf(GroupOrder, entry.Candidate.Group))
            .Select(entry => entry.Candidate.Slug);
        var container = item.Containers.FirstOrDefault(candidate => candidate.IsPageServed)?.Slug;
        var oldestDay = DateOnly.FromDateTime(window.ToUtc).AddDays(-PeriodChange.MinimumDays);
        var slugs = related.Append(container).OfType<string>().Distinct(StringComparer.Ordinal).ToList();
        var priced = (await comparisonItemQuery.GetWithHistoryAsync(item.Game.Identifier, slugs, oldestDay, cancellationToken))
            .Select(found => new Choice(found.Slug, found.Name, found.ImageSourceUrl, found))
            .ToList();

        var others = priced.Where(choice => choice.Value != container).ToList();
        return others.Take(1)
            .Concat(priced.Where(choice => choice.Value == container))
            .Concat(indexes.Where(index => PeriodChange.IsLine(index.Points)).Take(1).Select(index => new Choice(index.Value, index.Name, null)))
            .Concat(others.Skip(1))
            .Take(options.Value.MaximumChoices)
            .ToList();
    }

    /// <summary>The indexes of the game with their values in the window, one that holds the item first.</summary>
    private async Task<IReadOnlyList<Partner>> ReadIndexesAsync(ItemPageContext context, ChartSeriesWindow window, CancellationToken cancellationToken)
    {
        var memberships = context.Item.IndexMemberships.Select(membership => membership.IndexSlug).ToHashSet(StringComparer.Ordinal);
        return (await indexListQuery.GetAsync(cancellationToken)).Indexes
            .Where(index => string.Equals(index.GameSlug, context.Item.Game.Slug, StringComparison.Ordinal))
            .OrderByDescending(index => memberships.Contains(index.Slug))
            .Select(index => new Partner(
                IndexPrefix + index.Slug,
                index.Name,
                index.Name,
                null,
                $"/indexes/{index.Slug}/",
                index.Sparkline.Where(point => point.Date >= window.FirstDay).Select(point => new ChartPoint(point.Date, point.Value)).ToList(),
                index.Identifier))
            .ToList();
    }

    private async Task<Partner?> FindPartnerAsync(ItemPageReadModel item, string value, List<Choice> choices, IReadOnlyList<Partner> indexes, ChartSeriesWindow window, CancellationToken cancellationToken)
    {
        if (value.StartsWith(IndexPrefix, StringComparison.Ordinal))
        {
            return indexes.FirstOrDefault(index => index.Value == value) is { } index ? await WithWholeWindowAsync(index, window, cancellationToken) : null;
        }

        if (value.Length is 0 or > MaximumParameterLength
            || value == item.Item.Slug
            || (choices.Find(choice => choice.Value == value)?.Item ?? await comparisonItemQuery.GetAsync(item.Game.Identifier, value, cancellationToken)) is not { } found)
        {
            return null;
        }

        return new Partner(
            found.Slug,
            found.Name,
            VariantLabels.Shown(found.VariantLabel) is { } label && label != found.Name ? text["NameWithVariant", found.Name, label].Value : found.Name,
            found.ImageSourceUrl,
            found.IsPageServed ? ItemPageBodyBuilder.ItemPath(item.Game.Slug, found.Slug) : null,
            await ReadHistoryAsync(found.VariantIdentifier, window, cancellationToken));
    }

    /// <summary>The list of indexes holds the last 90 days only; a longer window needs the values of the one that is drawn.</summary>
    private async Task<Partner> WithWholeWindowAsync(Partner index, ChartSeriesWindow window, CancellationToken cancellationToken)
    {
        if (index.IndexIdentifier is not { } identifier || index.Points.Count == 0 || index.Points[0].Date <= window.FirstDay.AddDays(1))
        {
            return index;
        }

        var values = await indexValuesQuery.GetAsync(identifier, window.FromUtc, window.ToUtc, IndexValueGranularity.Daily, cancellationToken);
        return values is null
            ? index
            : index with { Points = values.Values.Select(value => new ChartPoint(DateOnly.FromDateTime(value.PeriodStartUtc), value.Value)).ToList() };
    }

    /// <summary>The window is that of the price history above, so the line of the item itself costs no second read.</summary>
    private async Task<List<ChartPoint>> ReadHistoryAsync(int variantIdentifier, ChartSeriesWindow window, CancellationToken cancellationToken)
    {
        var history = await priceHistoryQuery.GetAsync(variantIdentifier, null, window.FromUtc, window.ToUtc, PriceHistoryGranularity.Daily, cancellationToken);
        return (history?.Points ?? [])
            .Select(point => new ChartPoint(DateOnly.FromDateTime(point.PeriodStartUtc), point.Close))
            .Where(point => point.Date >= window.FirstDay)
            .ToList();
    }

    /// <summary>Both lines over the days they have in common, as the change since the first of them; null when that is no line.</summary>
    private static PairedLines? Pair(List<ChartPoint> own, List<ChartPoint> other)
    {
        if (own.Count == 0 || other.Count == 0)
        {
            return null;
        }

        var ownDays = GapFiller.Fill(own);
        var otherDays = GapFiller.Fill(other);
        var first = ownDays[0].Date > otherDays[0].Date ? ownDays[0].Date : otherDays[0].Date;
        var last = ownDays[^1].Date < otherDays[^1].Date ? ownDays[^1].Date : otherDays[^1].Date;
        var ownShared = ownDays.Where(point => point.Date >= first && point.Date <= last).ToList();
        var otherShared = otherDays.Where(point => point.Date >= first && point.Date <= last).ToList();
        return PeriodChange.Over(ownShared) is { } ownChange && PeriodChange.Over(otherShared) is { } otherChange
            ? new PairedLines(SinceStart(ownShared), SinceStart(otherShared), ownChange.Percent, otherChange.Percent, ownChange.Days)
            : null;
    }

    private static List<ChartPoint> SinceStart(List<ChartPoint> points) =>
        points.ConvertAll(point => point with { Value = ((point.Value / points[0].Value) - 1m) * 100m });

    private ComparisonChart BuildChart(string ownShortName, string ownName, Partner partner, PairedLines lines)
    {
        const int OwnSlot = SvgChartRenderer.MinimumSlot;
        const int PartnerSlot = OwnSlot + 1;
        var rendering = SvgChartRenderer.Render(
            [new NamedSeries(ownName, OwnSlot, lines.Own), new NamedSeries(partner.LongName, PartnerSlot, lines.Partner)],
            ChartUnit.PercentChange,
            formatter);
        return new ComparisonChart(
            rendering,
            [
                new(OwnSlot, ownName, formatter.FormatChangePercent(lines.OwnChange), JoinValues(lines.Own)),
                new(PartnerSlot, partner.LongName, formatter.FormatChangePercent(lines.PartnerChange), JoinValues(lines.Partner), partner.Url),
            ],
            Sentence(ownShortName, partner.Name, lines),
            lines.Own[0].Date,
            text["Period", lines.Days].Value);
    }

    private string Sentence(string ownName, string partnerName, PairedLines lines) => text[
        Math.Sign(lines.OwnChange) * Math.Sign(lines.PartnerChange) < 0 ? "Opposite" : "Alike",
        text[Direction(lines.OwnChange), ownName, Size(lines.OwnChange)].Value,
        text[Direction(lines.PartnerChange), partnerName, Size(lines.PartnerChange)].Value].Value;

    private string Direction(decimal change) => formatter.GetChangeDirection(change).ToString();

    /// <summary>The change as the legend prints it, without its sign: the verb says the direction.</summary>
    private string Size(decimal change) => formatter.FormatChangePercent(Math.Abs(change)).Replace("+", string.Empty, StringComparison.Ordinal);

    private static string JoinValues(IReadOnlyList<ChartPoint> points) =>
        string.Join(' ', points.Select(point => point.Value.ToString("0.#", CultureInfo.InvariantCulture)));

    private sealed record Choice(string Value, string Name, string? ImageKey, ComparisonItemReadModel? Item = null);

    private sealed record Partner(string Value, string Name, string LongName, string? ImageKey, string? Url, List<ChartPoint> Points, short? IndexIdentifier = null);

    private sealed record PairedLines(IReadOnlyList<ChartPoint> Own, IReadOnlyList<ChartPoint> Partner, decimal OwnChange, decimal PartnerChange, int Days);
}
