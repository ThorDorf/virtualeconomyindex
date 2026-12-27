using System.Globalization;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Indexes;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.SparklineRendering;
using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Components.TagHelpers;
using VirtualEconomyIndex.Web.Pages.Indexes.Index;
using VirtualEconomyIndex.Web.Seo.IndexStates;
using VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob.Contracts;
using CurrencyCode = VirtualEconomyIndex.Domain.Pricing.CurrencyCode;

namespace VirtualEconomyIndex.Web.Pages.Indexes;

/// <summary>How the value of an index is said: points, a market value, or what its fixed basket costs.</summary>
/// <param name="AmountPerPoint">What one point is worth in <paramref name="CurrencyCode"/>; null for an index in points.</param>
/// <param name="CurrencyCode">The currency of the amount.</param>
public sealed record IndexLevel(decimal? AmountPerPoint, string? CurrencyCode);

/// <summary>The words, numbers and panels that the list of indexes and the index pages share.</summary>
public sealed class IndexTexts(IDisplayFormatter formatter, IStringLocalizer<IndexModel> text, IOptions<IndexPageOptions> options, IConfiguration configuration, IPageIndexStateResolver indexStates)
{
    /// <summary>What the index is about in the words of a player; its official name when it has no title.</summary>
    public string Title(string indexSlug, string name) => text[$"Title.{indexSlug}"] is { ResourceNotFound: false } title ? title.Value : name;

    public int Tint(string indexSlug) => options.Value.StageHues.TryGetValue(indexSlug, out var hue) ? hue : options.Value.DefaultStageHue;

    /// <summary>
    /// The level of an index. The units of a fixed basket are in proportion to its quantities, so one item tells what a point costs.
    /// While an item is missing from the basket there is no honest cost, and the index is in points.
    /// </summary>
    public IndexLevel LevelOf(string indexSlug, decimal divisor, int constituentCount, string? sourceKey, decimal units, string? currencyCode)
    {
        var currency = currencyCode ?? CurrencyCode.UnitedStatesDollar.Value;
        if (string.Equals(indexSlug, options.Value.MarketCapitalisationIndexSlug, StringComparison.Ordinal))
        {
            return new IndexLevel(1m, currency);
        }

        var definition = IndexDefinitionOptions.Read(configuration, indexSlug);
        if (definition is not { IsBasketCost: true } || sourceKey is null || units <= 0m)
        {
            return new IndexLevel(null, null);
        }

        var quantities = configuration.GetSection($"{IndexDefinitionOptions.SectionPath(indexSlug)}:Rule:Quantities");
        var quantity = quantities.GetValue<decimal>(sourceKey);
        return quantity > 0m && quantities.GetChildren().Count() == constituentCount
            ? new IndexLevel(divisor * quantity / units, currency)
            : new IndexLevel(null, null);
    }

    /// <summary>The value in words, such as "3.93B gp", "$202.3M" or "1,000.86 points".</summary>
    public string LevelText(IndexLevel level, decimal value)
    {
        ArgumentNullException.ThrowIfNull(level);
        return level.AmountPerPoint is { } amount
            ? formatter.FormatMarketValue(value * amount, level.CurrencyCode)
            : text["Points", formatter.FormatIndexValue(value)].Value;
    }

    /// <summary>The indexes as panels, the largest change first and those without a line last. An index without a value, or whose page is not served yet, has none.</summary>
    public async Task<IReadOnlyList<IndexPanel>> PanelsOfAsync(IReadOnlyList<IndexListEntryReadModel> all, CancellationToken cancellationToken, string? exceptSlug = null)
    {
        ArgumentNullException.ThrowIfNull(all);
        var panels = new List<(IndexPanel Panel, decimal Change)>();
        foreach (var index in all.Where(index => index.CurrentValue is not null && index.Slug != exceptSlug))
        {
            if (await indexStates.ResolveAsync(IndexPageBodyBuilder.IndexPath(index.Slug), cancellationToken) != IndexState.Hidden)
            {
                panels.Add(PanelOf(index, all));
            }
        }

        return [.. panels
            .OrderByDescending(entry => entry.Change)
            .Take(exceptSlug is null ? panels.Count : options.Value.OtherIndexCount)
            .Select(entry => entry.Panel)];
    }

    private (IndexPanel Panel, decimal Change) PanelOf(IndexListEntryReadModel index, IReadOnlyList<IndexListEntryReadModel> all)
    {
        var first = index.Constituents.Count == 0 ? null : index.Constituents[0];
        var level = LevelOf(index.Slug, index.Divisor, index.ConstituentCount, first?.SourceKey, first?.Units ?? 0m, index.CurrencyCode);
        var points = IndexPageBodyBuilder.EndAtCurrentValue(
            [.. index.Sparkline.Select(point => new ChartPoint(point.Date, point.Value))], index.CurrentValue, index.CurrentValueAtUtc);
        var change = PeriodChange.Over(points);
        var levelText = LevelText(level, index.CurrentValue!.Value);

        var panel = new IndexPanel(
            IndexPageBodyBuilder.IndexPath(index.Slug),
            index.GameName ?? string.Empty,
            Title(index.Slug, index.Name),
            PicturesOf(index, all),
            Tint(index.Slug),
            change is null ? levelText : formatter.FormatChangePercent(change.Percent),
            ArrowOf(change?.Percent),
            change is null ? null : text["ChangeWindowDays", change.Days].Value,
            change is null ? null : levelText,
            change is null ? null : LineOf(points));
        return (panel, Math.Abs(change?.Percent ?? 0m));
    }

    /// <summary>
    /// Items that look the same, such as treasure maps, show their picture once. An index of everything holds no items of its own and
    /// shows those of another index, after the ones that index shows itself.
    /// </summary>
    private List<string> PicturesOf(IndexListEntryReadModel index, IReadOnlyList<IndexListEntryReadModel> all)
    {
        var count = options.Value.PanelPictureCount;
        return index.Constituents.Count == 0
            ? [.. BorrowedPicturesOf(index.Slug, all).Skip(count).Take(count)]
            : [.. index.Constituents.Select(constituent => constituent.ImageSourceUrl).Distinct().Take(count)];
    }

    /// <summary>The pictures that an index without items of its own shows; none when no other index lends it any.</summary>
    public IReadOnlyList<string> BorrowedPicturesOf(string indexSlug, IReadOnlyList<IndexListEntryReadModel> all) =>
        options.Value.BorrowedPictures.TryGetValue(indexSlug, out var lender)
            ? [.. (all.FirstOrDefault(other => other.Slug == lender)?.Constituents ?? []).Select(constituent => constituent.ImageSourceUrl)]
            : [];

    public string? ArrowOf(decimal? changePercent) => formatter.GetChangeDirection(changePercent) switch
    {
        ChangeDirection.Gain => IconNames.ArrowUp,
        ChangeDirection.Loss => IconNames.ArrowDown,
        _ => null,
    };

    private static IndexPanelLine? LineOf(IReadOnlyList<ChartPoint> points)
    {
        var line = SparklineRenderer.Render([.. GapFiller.Fill(points).Select(point => point.Value)], IndexPanelLine.Width, IndexPanelLine.Height);
        return line.IsEmpty
            ? null
            : new IndexPanelLine(
                line.PolylinePoints,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"{line.PolylinePoints} {IndexPanelLine.Width - IndexPanelLine.Padding},{IndexPanelLine.Height} {IndexPanelLine.Padding},{IndexPanelLine.Height}"));
    }
}
