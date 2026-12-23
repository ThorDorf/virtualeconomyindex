using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Seo.Routing;

namespace VirtualEconomyIndex.Web.Tests.Components.Formatting;

/// <summary>Prices on the pages of a game with its own currency are whole numbers of that currency and are never converted (decision URL-3).</summary>
public sealed class PageCurrencyTests
{
    private static DisplayFormatter CreateFormatter(string? gameSlug, string? indexSlug = null)
    {
        var httpContext = new DefaultHttpContext();
        if (gameSlug is not null)
        {
            httpContext.Request.RouteValues["gameSlug"] = gameSlug;
        }

        if (indexSlug is not null)
        {
            httpContext.Request.RouteValues["indexSlug"] = indexSlug;
        }

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Indexes:Definitions:osrs-100:GameSlug"] = "osrs", ["Indexes:Definitions:cs2-100:GameSlug"] = "cs2" })
            .Build();
        return DisplayFormatterFactory.Create(
            pageCurrency: new PageCurrency(new HttpContextAccessor { HttpContext = httpContext }, new FakeGameSlugCache(), configuration));
    }

    [Theory]
    [InlineData("osrs", 1_234_567, "1.2M gp")]
    [InlineData("osrs", 12_345_678_901, "12.3B gp")]
    [InlineData("osrs", 476_800, "476,800 gp")]
    [InlineData("cs2", 12_345, "$12,345")]
    public void A_tile_shortens_a_price_of_many_digits(string gameSlug, long price, string expected) =>
        Assert.Equal(expected, CreateFormatter(gameSlug).FormatShortPrice(price));

    [Fact]
    public void A_page_of_a_game_with_its_own_currency_shows_whole_gold_pieces()
    {
        var formatter = CreateFormatter("osrs");

        Assert.Equal("1,234 gp", formatter.FormatPrice(1234m));
        Assert.Equal("8,194,000,000 gp", formatter.FormatPrice(8194000000m));
        Assert.False(formatter.PricesAreConvertible);
    }

    [Theory]
    [InlineData("cs2")]
    [InlineData(null)]
    public void Every_other_page_shows_dollars(string? gameSlug)
    {
        var formatter = CreateFormatter(gameSlug);

        Assert.Equal("$12.50", formatter.FormatPrice(12.5m));
        Assert.True(formatter.PricesAreConvertible);
    }

    [Fact]
    public void The_page_of_an_index_shows_the_currency_of_its_game()
    {
        Assert.Equal("1,234 gp", CreateFormatter(null, "osrs-100").FormatPrice(1234m));
        Assert.Equal("$1,234.00", CreateFormatter(null, "cs2-100").FormatPrice(1234m));
        Assert.Equal("$1,234.00", CreateFormatter(null, "unknown").FormatPrice(1234m));
    }

    [Fact]
    public async Task A_text_shows_the_currency_of_the_game_it_is_about_and_only_that_text()
    {
        var formatter = CreateFormatter(null);

        Assert.Equal("1,234 gp", await FormatInTextAsync("osrs"));
        Assert.Equal("$1,234.00", formatter.FormatPrice(1234m));

        async Task<string> FormatInTextAsync(string gameSlug)
        {
            PageCurrency.UseGameOfText(gameSlug);
            await Task.Yield();
            return formatter.FormatPrice(1234m);
        }
    }

    [Fact]
    public void A_currency_code_that_is_given_wins_over_the_page()
    {
        Assert.Equal("$12.50", CreateFormatter("osrs").FormatPrice(12.5m, "USD"));
        Assert.Equal("13 gp", CreateFormatter(null).FormatPrice(12.5m, "OSRSCOINS"));
    }

    private sealed class FakeGameSlugCache : IGameSlugCache
    {
        public bool Contains(string slug) => true;

        public string? GetCurrencyCode(string slug) => slug == "osrs" ? "OSRSCOINS" : null;
    }
}
