using VirtualEconomyIndex.Web.Pages.Play.HigherOrLower;

namespace VirtualEconomyIndex.Web.Tests.Pages.Play.HigherOrLower;

public sealed class HigherOrLowerRoundTests
{
    private static readonly DateOnly PriceDate = new(2026, 12, 21);

    [Fact]
    public void The_same_seed_gives_the_same_items_whatever_order_the_database_returns()
    {
        var items = HigherOrLowerTestItems.Many(60);
        var seed = HigherOrLowerRound.CreateSeed(PriceDate, 0);

        var first = HigherOrLowerRound.Draw(items, seed, 10, 15m, 10m);
        var second = HigherOrLowerRound.Draw(items.Reverse().ToList(), seed, 10, 15m, 10m);

        Assert.Equal(11, first.Count);
        Assert.Equal(first, second);
        Assert.Equal(11, first.Distinct().Count());
    }

    [Fact]
    public void Another_day_and_every_free_game_give_another_order()
    {
        var items = HigherOrLowerTestItems.Many(60);
        ulong[] seeds =
        [
            HigherOrLowerRound.CreateSeed(PriceDate, 0),
            HigherOrLowerRound.CreateSeed(PriceDate.AddDays(1), 0),
            HigherOrLowerRound.CreateSeed(PriceDate, 1),
            HigherOrLowerRound.CreateSeed(PriceDate, 2),
        ];

        var orders = seeds.Select(seed => string.Join(',', HigherOrLowerRound.Draw(items, seed, 10, 15m, 10m).Select(item => item.VariantIdentifier)));

        Assert.Equal(seeds.Length, orders.Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void Neighbours_never_have_nearly_the_same_price_and_stay_within_the_highest_ratio()
    {
        var items = HigherOrLowerTestItems.Many(60);

        for (var freeGameNumber = 0; freeGameNumber < 200; freeGameNumber++)
        {
            var drawn = HigherOrLowerRound.Draw(items, HigherOrLowerRound.CreateSeed(PriceDate, freeGameNumber), 10, 15m, 10m);

            Assert.All(drawn.Zip(drawn.Skip(1)), pair =>
            {
                var ratio = Math.Max(pair.First.ClosePrice, pair.Second.ClosePrice) / Math.Min(pair.First.ClosePrice, pair.Second.ClosePrice);
                Assert.InRange(ratio, 1.15m, 10m);
            });
        }
    }

    [Fact]
    public void A_pair_above_the_highest_ratio_is_used_when_nothing_else_is_left()
    {
        var drawn = HigherOrLowerRound.Draw([HigherOrLowerTestItems.Item(1, 1m), HigherOrLowerTestItems.Item(2, 500m)], 1, 10, 15m, 10m);

        Assert.Equal(2, drawn.Count);
    }

    [Fact]
    public void The_round_ends_early_when_every_other_item_costs_nearly_the_same()
    {
        var drawn = HigherOrLowerRound.Draw([HigherOrLowerTestItems.Item(1, 10m), HigherOrLowerTestItems.Item(2, 10.5m)], 1, 10, 15m, 10m);

        Assert.Single(drawn);
    }

    [Fact]
    public void A_round_mixes_the_categories_of_a_game_whose_dearest_items_are_mostly_one_kind()
    {
        var items = HigherOrLowerTestItems.Many(60)
            .Select((item, position) => item with { CategoryPath = position % 6 == 0 ? "rifles/ak-47" : position % 6 == 1 ? "stickers" : "knives/karambit" })
            .ToList();

        var round = HigherOrLowerRound.Draw(items, HigherOrLowerRound.CreateSeed(new DateOnly(2026, 12, 21), 0), 11, 15m, 1_000m);

        Assert.All(round.CountBy(item => item.CategoryPath!), category => Assert.InRange(category.Value, 3, 5));
    }
}
