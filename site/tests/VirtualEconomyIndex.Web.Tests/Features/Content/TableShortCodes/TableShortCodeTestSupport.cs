using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Data.Fees;
using VirtualEconomyIndex.Data.Queries.Marketplaces;
using VirtualEconomyIndex.Domain.Calculators.MarketplaceProfit;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Web.Components.DataTable;
using VirtualEconomyIndex.Web.Features.Affiliates.Links;
using VirtualEconomyIndex.Web.Features.Affiliates.Redirect;
using VirtualEconomyIndex.Web.Features.Content.TableShortCodes;
using VirtualEconomyIndex.Web.Hosting;
using VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.TableShortCodes;

/// <summary>Builders the table source tests share.</summary>
internal static class TableShortCodeTestSupport
{
    /// <summary>More rows than the largest table may have.</summary>
    public const int ManyRows = 60;

    public const int MaximumRows = 50;

    public static DateTime ObservedAtUtc => InlineShortCodeTestSupport.Now.UtcDateTime.AddMinutes(-5);

    public static TableBlockFactory Table(Action<TableShortCodeOptions>? configure = null)
    {
        var options = new TableShortCodeOptions();
        configure?.Invoke(options);
        var provider = new ServiceCollection()
            .AddLogging()
            .AddLocalization(localization => localization.ResourcesPath = WebHostServiceCollectionExtensions.ResourcesPath)
            .BuildServiceProvider();
        return new TableBlockFactory(
            provider.GetRequiredService<IStringLocalizer<TableShortCodesModule>>(),
            InlineShortCodeTestSupport.Formatter,
            InlineShortCodeTestSupport.Values,
            InlineShortCodeTestSupport.PriceFilter,
            Microsoft.Extensions.Options.Options.Create(options));
    }

    public static async Task<TableBlockViewModel?> BuildAsync(ITableShortCodeSource source, params string[] arguments) =>
        await source.BuildAsync(arguments, InlineShortCodeTestSupport.GameContext, CancellationToken.None);

    /// <summary>The table of a source, after checking that every cell has a column and no text is a missing resource.</summary>
    public static async Task<TableBlockViewModel> BuildTableAsync(ITableShortCodeSource source, params string[] arguments)
    {
        var table = await BuildAsync(source, arguments);
        Assert.NotNull(table);
        Assert.Contains(' ', table.Caption);
        Assert.Contains(' ', table.SourceNote);
        var keys = table.Columns.Select(column => column.Key).ToList();
        Assert.All(table.Columns, column => Assert.NotEqual("Column" + column.Key, column.Header));
        Assert.All(table.Rows, row => Assert.Equal(keys.Order(), row.Cells.Keys.Order()));
        return table;
    }

    public static string Cell(this DataTableRow row, string key) => InlineShortCodeTestSupport.Render(row.Cells[key]);

    public static IEnumerable<string> Cells(this TableBlockViewModel table, string key) => table.Rows.Select(row => row.Cell(key));

    public static MarketplaceListEntryReadModel Marketplace(
        string name, DateOnly? verifiedOn = null, int itemCoverage = 0, int cheapestCount = 0, decimal cheapestShare = 0m) =>
        new(
            1, name, name, name.ToLowerInvariant(), "https://example.test", MarketplaceType.PeerToPeer,
            new MarketplaceFeeSettings(name, verifiedOn is null
                ? new MarketplaceFeeSchedule(MarketplaceFeeModel.Percentage, null, null, null, null)
                : new MarketplaceFeeSchedule(MarketplaceFeeModel.Percentage, 2.5m, 15m, 1m, 3m), MarketplaceFeeNotes.None, verifiedOn, null, verifiedOn is not null),
            itemCoverage, cheapestCount, cheapestShare, ObservedAtUtc);

    internal sealed class FakeMarketplaces(params MarketplaceListEntryReadModel[] marketplaces) : IMarketplaceListQuery
    {
        public Task<MarketplaceListReadModel> GetAsync(CancellationToken cancellationToken) => Task.FromResult(new MarketplaceListReadModel(marketplaces));
    }

    /// <summary>Links to <c>/go/{marketplace}/</c>; the marketplace <c>paying</c> has an affiliate link.</summary>
    internal sealed class FakeLinkBuilder : IOutboundMarketplaceLinkBuilder
    {
        public OutboundMarketplaceLink Build(string marketplaceSlug, string? itemSlug, string? variantSlug, AffiliatePlacement placement) =>
            new($"/go/{marketplaceSlug}/", marketplaceSlug == "paying", "nofollow noopener", marketplaceSlug == "paying" ? "affiliate link" : null);
    }
}
