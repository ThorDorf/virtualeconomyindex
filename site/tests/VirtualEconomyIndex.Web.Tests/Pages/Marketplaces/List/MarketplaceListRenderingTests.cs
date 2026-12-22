using AngleSharp.Html.Parser;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Fees;
using VirtualEconomyIndex.Data.Queries.Marketplaces;
using VirtualEconomyIndex.Domain.Calculators.MarketplaceProfit;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Seo.IndexStates;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Pages.Marketplaces.List;

/// <summary>The marketplace list rendered by the real Web host with fake queries and no database (task WEB-035).</summary>
public sealed class MarketplaceListRenderingTests
{
    [Fact]
    public async Task Only_served_profiles_are_linked_and_unconfirmed_fees_show_no_number()
    {
        var names = await GetRowsAsync("/marketplaces/", Entry(1, "Alpha", 2m, false), Entry(2, "Beta", 5m, true));

        Assert.Equal(["Alpha", "Beta"], names.Select(row => row.Name));
        Assert.Equal([null, "/marketplaces/beta/"], names.Select(row => row.Path));
        Assert.Equal([false, true], names.Select(row => row.SellerFee.Contains('%')));
    }

    [Fact]
    public async Task Sorting_by_seller_fee_puts_unconfirmed_fees_last()
    {
        var rows = await GetRowsAsync(
            "/marketplaces/?sort=seller-fee&direction=ascending",
            Entry(1, "Alpha", 1m, false),
            Entry(2, "Beta", 12m, true),
            Entry(3, "Gamma", 2m, true));

        Assert.Equal(["Gamma", "Beta", "Alpha"], rows.Select(row => row.Name));
    }

    private static MarketplaceListEntryReadModel Entry(short identifier, string name, decimal sellerFee, bool confirmed) => new(
        identifier,
        name,
        name,
        name.ToLowerInvariant(),
        "https://example.invalid/",
        MarketplaceType.PeerToPeer,
        new MarketplaceFeeSettings(name, new MarketplaceFeeSchedule(MarketplaceFeeModel.Percentage, 0m, sellerFee, 0m, 0m), MarketplaceFeeNotes.None, null, null, confirmed),
        10,
        5,
        0.5m,
        new DateTime(2026, 12, 16, 13, 55, 0, DateTimeKind.Utc));

    private static async Task<List<(string Name, string? Path, string SellerFee)>> GetRowsAsync(string path, params MarketplaceListEntryReadModel[] entries)
    {
        using var baseFactory = new HostingWebApplicationFactory();
        using var factory = baseFactory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IMarketplaceListQuery>();
            services.AddScoped<IMarketplaceListQuery>(_ => new FakeMarketplaceListQuery(entries));
            services.RemoveAll<IPageIndexStateResolver>();
            services.AddScoped<IPageIndexStateResolver, BetaIsServed>();
        }));
        using var client = factory.CreateClient();
        var document = await new HtmlParser().ParseDocumentAsync(await client.GetStringAsync(new Uri(path, UriKind.Relative)));
        return document.QuerySelectorAll("table.data-table tbody tr")
            .Select(row => (
                row.QuerySelector("th")!.TextContent.Trim(),
                row.QuerySelector("th a")?.GetAttribute("href"),
                row.QuerySelectorAll("td")[1].TextContent.Trim()))
            .ToList();
    }

    private sealed class FakeMarketplaceListQuery(MarketplaceListEntryReadModel[] entries) : IMarketplaceListQuery
    {
        public Task<MarketplaceListReadModel> GetAsync(CancellationToken cancellationToken) =>
            Task.FromResult(new MarketplaceListReadModel(entries));
    }

    private sealed class BetaIsServed : IPageIndexStateResolver
    {
        public Task<IndexState> ResolveAsync(string urlPath, CancellationToken cancellationToken) =>
            Task.FromResult(urlPath == "/marketplaces/beta/" ? IndexState.Indexable : IndexState.Hidden);
    }
}
