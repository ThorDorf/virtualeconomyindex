using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Worker.Jobs.ReferencePriceJob;
using VirtualEconomyIndex.Worker.Jobs.ReferencePriceJob.Evidence;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.ReferencePriceJob.Evidence;

/// <summary><see cref="PriceEvidenceFilter"/> with prices as they were seen on the marketplaces in December 2026.</summary>
public sealed class PriceEvidenceFilterTests
{
    private const int Variant = 7;
    private static readonly DateTime Now = new(2026, 12, 23, 13, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime SeenAt = Now.AddMinutes(-5);

    private readonly FakePriceEvidenceStore store = new();
    private readonly Dictionary<int, decimal> previousCloses = [];

    [Fact]
    public async Task One_joke_offer_gives_no_price()
    {
        var row = Assert.Single(await FilterAsync("cs2", stored: null, Ask(1, 100_000m)));

        Assert.Null(row.Price);
        Assert.Null(row.LowestPrice);
        Assert.Equal(0, row.MarketplaceCount);
        Assert.Equal(0m, row.ListedValue);
    }

    [Theory]
    [InlineData(2.25, null, 2, false)]
    [InlineData(2.25, null, 3, true)]
    [InlineData(0.45, null, 2, true)]
    [InlineData(2.25, 1.10, 2, true)]
    public async Task A_colour_far_above_the_other_colours_needs_sales_or_three_sellers(double price, double? medianSale, int sellers, bool hasPrice)
    {
        const string name = "Sealed Graffiti | Bock Bock (Monster Purple)";
        store.CheapestAsks[name] = (decimal)price;
        store.CheapestAsks["Sealed Graffiti | Bock Bock (Blood Red)"] = 0.22m;
        store.CheapestAsks["Sealed Graffiti | Bock Bock (Frog Green)"] = 0.24m;
        store.CheapestAsks["Sealed Graffiti | Bock Bock (Wire Blue)"] = 3m;
        store.CheapestAsks["Sealed Graffiti | Kiss (Wire Blue)"] = 9m;
        if (medianSale is { } median)
        {
            store.MedianSales[Variant] = (decimal)median;
        }

        var asks = Enumerable.Range(1, sellers).Select(marketplace => Ask((short)marketplace, (decimal)price, 4)).ToArray();

        Assert.Equal(hasPrice, Assert.Single(await FilterAsync("cs2", stored: (decimal)price, name, asks)).Price is not null);
    }

    [Fact]
    public async Task One_seller_with_the_same_offer_on_two_marketplaces_is_still_one_offer()
    {
        Assert.Null(Assert.Single(await FilterAsync("cs2", stored: null, Ask(1, 10_416.75m), Ask(2, 10_416.75m))).Price);
    }

    [Theory]
    [InlineData(9_000, 1)]
    [InlineData(10_416.75, 3)]
    public async Task Two_offers_are_evidence(double secondPrice, int secondQuantity)
    {
        Assert.NotNull(Assert.Single(await FilterAsync("cs2", stored: null, Ask(1, 10_416.75m), Ask(2, (decimal)secondPrice, secondQuantity))).Price);
    }

    [Fact]
    public async Task Two_joke_offers_are_no_evidence_where_marketplaces_do_not_count()
    {
        Assert.Null(Assert.Single(await FilterAsync("ffxiv", stored: null, Ask(1, 475_000_000m), Ask(2, 999_999_999m))).Price);
    }

    [Theory]
    [InlineData(40_000, true)]
    [InlineData(30_000, false)]
    public async Task Sales_are_evidence_up_to_three_times_their_price(double averageSale, bool hasPrice)
    {
        store.AverageSales[Variant] = (decimal)averageSale;

        Assert.Equal(hasPrice, Assert.Single(await FilterAsync("ffxiv", stored: null, Ask(1, 100_000m))).Price is not null);
    }

    [Fact]
    public async Task A_buy_order_near_the_price_is_evidence()
    {
        Assert.NotNull(Assert.Single(await FilterAsync("cs2", stored: null, Ask(1, 12_000m) with { HighestBuyOrderPrice = 9_000m })).Price);
    }

    [Fact]
    public async Task A_known_sale_is_evidence_until_there_are_newer_ones()
    {
        Assert.NotNull(Assert.Single(await FilterAsync("cs2", stored: null, "Rare", Ask(1, 68_000m))).Price);
        Assert.Null(Assert.Single(await FilterAsync("cs2", stored: null, "Rare", Ask(1, 999_999m))).Price);

        store.AverageSales[Variant] = 10_000m;
        Assert.Null(Assert.Single(await FilterAsync("cs2", stored: null, "Rare", Ask(1, 68_000m))).Price);
    }

    [Fact]
    public async Task Two_offers_far_above_the_sales_are_no_price_and_three_are()
    {
        store.AverageSales[Variant] = 378m;

        Assert.Null(Assert.Single(await FilterAsync("cs2", stored: null, Ask(1, 5_400m), Ask(2, 5_800m))).Price);
        Assert.NotNull(Assert.Single(await FilterAsync("cs2", stored: null, Ask(1, 5_400m), Ask(2, 5_800m), Ask(3, 5_900m))).Price);
    }

    [Fact]
    public async Task A_cheap_item_and_a_game_without_a_limit_need_no_evidence()
    {
        Assert.NotNull(Assert.Single(await FilterAsync("cs2", stored: null, Ask(1, 4_999m))).Price);
        Assert.NotNull(Assert.Single(await FilterAsync("osrs", stored: null, Ask(1, 8_200_000_000m))).Price);
    }

    /// <summary>Souvenir Tec-9 | Blue Blast and Brotherhood DBS: the same copies on several marketplaces.</summary>
    [Fact]
    public async Task Marketplaces_with_shared_offers_are_one_seller()
    {
        ReferencePriceAskRow[] asks = [Ask(1, 1_329m, 2) with { IsSharedOffer = true }, Ask(2, 1_343m, 3) with { IsSharedOffer = true }, Ask(3, 1_360m, 2) with { IsSharedOffer = true }];
        store.MedianSales[Variant] = 212m;
        Assert.Null(Assert.Single(await FilterAsync("cs2", stored: null, asks)).Price);

        store.MedianSales[Variant] = 500m;
        Assert.NotNull(Assert.Single(await FilterAsync("cs2", stored: null, asks)).Price);
    }

    [Fact]
    public async Task Three_sellers_outweigh_recent_sales()
    {
        store.MedianSales[Variant] = 2m;

        Assert.Null(Assert.Single(await FilterAsync("cs2", stored: null, Ask(1, 7m, 2), Ask(2, 8m, 5))).Price);
        Assert.NotNull(Assert.Single(await FilterAsync("cs2", stored: null, Ask(1, 7m, 2), Ask(2, 8m, 5), Ask(3, 9m, 2))).Price);
    }

    [Theory]
    [InlineData("rust", 1, null, false)]
    [InlineData("rust", 2, null, true)]
    [InlineData("rust", 2, 10.0, false)]
    [InlineData("rust", 2, 20.0, true)]
    [InlineData("cs2", 1, null, true)]
    public async Task The_only_seller_needs_more_than_one_copy_and_no_sudden_rise(string game, int quantity, double? previousClose, bool hasPrice)
    {
        if (previousClose is { } close)
        {
            previousCloses[Variant] = (decimal)close;
        }

        Assert.Equal(hasPrice, Assert.Single(await FilterAsync(game, stored: null, Ask(1, 30m, quantity))).Price is not null);

        store.AverageSales[Variant] = 25m;
        Assert.NotNull(Assert.Single(await FilterAsync(game, stored: null, Ask(1, 30m, quantity))).Price);
    }

    [Theory]
    [InlineData(10, 16)]
    [InlineData(10, 4)]
    public async Task A_jump_waits_until_a_later_reading_shows_it_too(double stored, double price)
    {
        store.EarlierAsk = (decimal)stored;

        Assert.Empty(await FilterAsync("osrs", (decimal)stored, Ask(1, (decimal)price)));
        Assert.Equal(SeenAt.AddMinutes(-30), store.AskedAtUtc);

        store.EarlierAsk = (decimal)price;
        Assert.Equal((decimal)price, Assert.Single(await FilterAsync("osrs", (decimal)stored, Ask(1, (decimal)price))).Price);
    }

    [Theory]
    [InlineData(10, 15)]
    [InlineData(0.02, 0.05)]
    public async Task A_smaller_change_and_a_very_cheap_item_do_not_wait(double stored, double price)
    {
        store.EarlierAsk = (decimal)stored;

        Assert.Single(await FilterAsync("osrs", (decimal)stored, Ask(1, (decimal)price)));
    }

    [Fact]
    public async Task A_jump_on_two_marketplaces_does_not_wait()
    {
        store.EarlierAsk = 10m;

        Assert.Single(await FilterAsync("cs2", stored: 10m, Ask(1, 16m), Ask(2, 17m)));
    }

    private static ReferencePriceAskRow Ask(short marketplace, decimal price, int quantity = 1) => new(Variant, marketplace, price, quantity, null, SeenAt);

    private Task<IReadOnlyList<ReferencePriceRow>> FilterAsync(string game, decimal? stored, params ReferencePriceAskRow[] asks) =>
        FilterAsync(game, stored, "Unknown", asks);

    private Task<IReadOnlyList<ReferencePriceRow>> FilterAsync(string game, decimal? stored, string name, params ReferencePriceAskRow[] asks)
    {
        store.Variants[Variant] = new PriceEvidenceVariant(game, name, stored);
        var options = new PriceEvidenceOptions
        {
            Games =
            {
                ["cs2"] = new PriceEvidenceGameOptions { EvidenceNeededAbove = 5_000m, KnownSales = { ["Rare"] = new KnownSaleOptions { Price = 60_000m, Source = "Test" } }, SimilarItems = { ["Sealed Graffiti | "] = new SimilarItemsOptions { MinimumPrice = 0.25m } } },
                ["rust"] = new PriceEvidenceGameOptions { EvidenceNeededAbove = 300m, OnlySellerNeedsEvidence = true },
                ["ffxiv"] = new PriceEvidenceGameOptions { EvidenceNeededAbove = 10_000m, MarketplacesAreEvidence = false },
            },
        };
        var lowest = asks.MinBy(ask => ask.LowestPrice)!;
        var row = new ReferencePriceRow(
            Variant,
            asks.Average(ask => ask.LowestPrice),
            lowest.LowestPrice,
            asks.Max(ask => ask.LowestPrice),
            lowest.MarketplaceIdentifier,
            (byte)asks.Length,
            null,
            asks.Sum(ask => ask.Quantity ?? 1),
            asks.Sum(ask => ask.LowestPrice),
            Now);
        return new PriceEvidenceFilter(store, Options.Create(options), Options.Create(new ReferencePriceJobOptions())).FilterAsync([row], asks.ToLookup(ask => ask.VariantIdentifier), previousCloses, CancellationToken.None);
    }
}
