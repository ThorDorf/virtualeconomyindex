using Microsoft.AspNetCore.Http;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Seo.Routing;

namespace VirtualEconomyIndex.Web.Tests.Components.Formatting;

/// <summary>Prices on the pages of a game with its own currency are whole numbers of that currency and are never converted (decision URL-3).</summary>
public sealed class PageCurrencyTests
{
    private static DisplayFormatter CreateFormatter(string? gameSlug)
    {
        var httpContext = new DefaultHttpContext();
        if (gameSlug is not null)
        {
            httpContext.Request.RouteValues["gameSlug"] = gameSlug;
        }

        return DisplayFormatterFactory.Create(
            pageCurrency: new PageCurrency(new HttpContextAccessor { HttpContext = httpContext }, new FakeGameSlugCache()));
    }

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
