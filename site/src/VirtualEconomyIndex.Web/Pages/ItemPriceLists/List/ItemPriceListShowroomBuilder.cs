using System.Globalization;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.ItemShowroom;
using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;

/// <summary>Builds the showroom of a game: one stage per famous item, with its price, its line and what that price buys.</summary>
public sealed class ItemPriceListShowroomBuilder(
    ItemPriceListReader reader,
    IItemPictureColour pictureColour,
    IStringLocalizer<ItemPriceListModel> text,
    IOptions<ItemPriceListOptions> options)
{
    private const int MinimumStages = 2;

    /// <summary>The showroom, or null for a game without one or while fewer than two of its items have a page and a line.</summary>
    /// <param name="gameSlug">The game.</param>
    /// <param name="page">What the stages share with the page they open: its heading as <see cref="StageContent.Kind"/>, its breadcrumb and its choices, which stand below the row of items.</param>
    /// <param name="cancellationToken">Stops the reading.</param>
    public async Task<ItemShowroomContent?> BuildAsync(string gameSlug, StageContent page, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(page);

        if (await reader.ReadShowroomAsync(gameSlug, cancellationToken) is not { } prices)
        {
            return null;
        }

        var showroom = options.Value.Games[gameSlug].Showroom!;
        var windowDays = options.Value.Games[gameSlug].ChangeWindowDaysOf(showroom.ListSlug);
        var rows = prices.Rows.ToDictionary(row => row.Name, StringComparer.OrdinalIgnoreCase);
        var comparison = rows.GetValueOrDefault(showroom.ComparisonItemName);
        var stages = showroom.ItemNames
            .Select(name => rows.GetValueOrDefault(name))
            .OfType<ItemPriceListRowReadModel>()
            .Where(row => row.UrlPath is not null && row.Closes.Count >= SvgChartRenderer.MinimumPoints)
            .Select(row => BuildStage(gameSlug, page, row, comparison, showroom.ComparisonItemsPerYear, windowDays))
            .ToList();
        return stages.Count < MinimumStages ? null : new ItemShowroomContent(text.ForGame("ShowroomLabel", gameSlug), stages, page.Choices, page.ChoicesLabel);
    }

    /// <summary>The name of the item is the headline and that of the page the small line above it. The full number stands on the page of the item.</summary>
    private StageContent BuildStage(string gameSlug, StageContent page, ItemPriceListRowReadModel row, ItemPriceListRowReadModel? comparison, int comparisonItemsPerYear, int windowDays)
    {
        var scale = StageNumberScale.For(row.Price);
        return page with
        {
            Name = row.Name,
            HasSmallKind = true,
            Lead = comparison is null ? null : Compare(gameSlug, row, comparison, comparisonItemsPerYear),
            ImageKey = row.ImageSourceUrl,
            Tint = pictureColour.GetHueStep(row.ImageSourceUrl, gameSlug),
            Number = scale.Print(row.Price),
            Unit = text["UnitGold"].Value,
            ChangePercent = row.ChangeWindowPercent,
            ChangeWindow = text.OfWindow("StageChangeWindow", gameSlug, windowDays),
            Note = text["ShowroomNote"].Value,
            Points = [.. row.Closes.Select(close => new ChartPoint(close.Date, close.Price / scale.Size))],
            PointFormat = scale.Format,
            Choices = null,
            ChoicesLabel = null,
            ActionText = text["StageItemLink", row.Name].Value,
            ActionUrl = row.UrlPath,
        };
    }

    /// <summary>What the price buys, such as "One blue partyhat buys 584 bonds. That is 29 years of membership."</summary>
    private string? Compare(string gameSlug, ItemPriceListRowReadModel row, ItemPriceListRowReadModel comparison, int comparisonItemsPerYear)
    {
        var count = Math.Floor(row.Price / comparison.Price);
        var years = Math.Floor(count / comparisonItemsPerYear);
        return count < 2m
            ? null
            : text.ForGame(
                years < 2m ? "ShowroomComparison" : "ShowroomComparisonYears",
                gameSlug,
                char.ToLowerInvariant(row.Name[0]) + row.Name[1..],
                count.ToString("N0", CultureInfo.InvariantCulture),
                years.ToString("N0", CultureInfo.InvariantCulture));
    }
}
