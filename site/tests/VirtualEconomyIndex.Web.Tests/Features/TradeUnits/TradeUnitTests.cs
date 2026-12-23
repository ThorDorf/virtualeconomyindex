using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Features.TradeUnits;
using VirtualEconomyIndex.Web.Tests.Pages.Items.Variant;

namespace VirtualEconomyIndex.Web.Tests.Features.TradeUnits;

public sealed class TradeUnitTests
{
    private const string KeySlug = "mann-co-supply-crate-key";

    [Theory]
    [InlineData("tf2", 88.2, "49 keys")]
    [InlineData("tf2", 9.18, "5.1 keys")]
    [InlineData("tf2", 1.79, "1 key")]
    [InlineData("tf2", 3600, "2,000 keys")]
    [InlineData("tf2", 0.18, "0.1 keys")]
    [InlineData("tf2", 0.17, null)]
    [InlineData("tf2", 1.80, null)]
    [InlineData("rust", 88.2, null)]
    [InlineData(null, 88.2, null)]
    public async Task A_price_is_counted_in_keys_only_in_the_game_that_pays_with_them(string? gameSlug, double amount, string? expected)
    {
        Assert.Equal(expected, await Create(gameSlug, keyPrice: 1.80m).CountAsync((decimal)amount, CancellationToken.None));
    }

    [Fact]
    public async Task Without_a_price_of_the_item_or_of_the_key_there_is_nothing_to_count()
    {
        Assert.Null(await Create("tf2", keyPrice: 1.80m).CountAsync(null, CancellationToken.None));
        Assert.Null(await Create("tf2", keyPrice: null).CountAsync(5m, CancellationToken.None));
    }

    private static TradeUnit Create(string? gameSlug, decimal? keyPrice)
    {
        var context = new DefaultHttpContext();
        if (gameSlug is not null)
        {
            context.Request.RouteValues["gameSlug"] = gameSlug;
        }

        return new TradeUnit(
            new HttpContextAccessor { HttpContext = context },
            new KeyQuery(keyPrice),
            VariantTestSupport.Localizer<TradeUnit>(),
            Options.Create(new TradeUnitOptions { ItemSlugs = { ["tf2"] = KeySlug } }));
    }

    private sealed class KeyQuery(decimal? price) : IItemPageQuery
    {
        public Task<ItemPageReadModel?> GetAsync(string gameSlug, string itemSlug, CancellationToken cancellationToken)
        {
            Assert.Equal(KeySlug, itemSlug);
            var key = VariantTestSupport.MakeVariant(1, "standard", "Standard", null) with { ReferencePrice = price is { } amount ? VariantTestSupport.Price(amount) : null };
            return Task.FromResult<ItemPageReadModel?>(VariantTestSupport.MakeItem(key));
        }
    }
}
