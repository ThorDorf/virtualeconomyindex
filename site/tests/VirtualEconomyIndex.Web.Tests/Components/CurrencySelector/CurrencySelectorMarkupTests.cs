using VirtualEconomyIndex.Web.Tests.StyleGuide;

namespace VirtualEconomyIndex.Web.Tests.Components.CurrencySelector;

public sealed class CurrencySelectorMarkupTests : IDisposable
{
    private const string Page = "currency-selector";

    private readonly StyleGuideApplicationFactory factory = new();

    public void Dispose() => factory.Dispose();

    [Theory]
    [InlineData("currency-selector--closed", false)]
    [InlineData("currency-selector--open", true)]
    [InlineData("currency-selector--hover", false)]
    [InlineData("currency-selector--focus", false)]
    public async Task Every_case_follows_the_menu_contract_inside_the_currency_block(string caseName, bool isOpen)
    {
        var document = await StyleGuideDocument.LoadAsync(factory, Page);

        var block = document.Case(caseName).QuerySelector("div.currency-selector");

        Assert.NotNull(block);
        Assert.Equal("currency", block.GetAttribute("data-enhance"));
        Assert.False(block.HasAttribute("data-ready"));
        var menu = block.QuerySelector(":scope > details.menu");
        Assert.NotNull(menu);
        Assert.Equal("menu", menu.GetAttribute("data-enhance"));
        Assert.Equal(isOpen, menu.HasAttribute("open"));
        Assert.NotNull(menu.QuerySelector(":scope > summary.menu__trigger"));
        Assert.NotNull(menu.QuerySelector(":scope > div.menu__panel > ul.menu__list"));
        Assert.All(menu.QuerySelectorAll(".menu__item"), item => Assert.Equal("button", item.LocalName));
    }

    [Fact]
    public async Task The_trigger_shows_us_dollars_and_has_a_hidden_name()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, Page);

        var trigger = document.Case("currency-selector--closed").QuerySelector("summary.menu__trigger")!;

        Assert.Equal("USD", trigger.QuerySelector(".currency-selector__current")!.TextContent);
        Assert.Equal("Currency", trigger.QuerySelector(".visually-hidden")!.TextContent);
    }

    [Fact]
    public async Task There_is_one_button_per_currency_in_order_and_only_us_dollars_are_pressed()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, Page);

        var buttons = document.Case("currency-selector--open").QuerySelectorAll("button.menu__item[data-currency]");

        Assert.Equal(
            ["USD", "EUR", "GBP", "PLN", "DKK", "SEK", "NOK", "CHF", "CAD", "AUD", "BRL", "TRY", "CNY"],
            buttons.Select(button => button.GetAttribute("data-currency")));
        Assert.All(buttons, button => Assert.Equal("button", button.GetAttribute("type")));
        Assert.Equal(["true"], buttons.Where(button => button.GetAttribute("data-currency") == "USD").Select(button => button.GetAttribute("aria-pressed")));
        Assert.All(buttons.Where(button => button.GetAttribute("data-currency") != "USD"), button => Assert.Equal("false", button.GetAttribute("aria-pressed")));
        Assert.Equal("Euro", buttons[1].QuerySelector(".currency-selector__name")!.TextContent);
    }

    [Fact]
    public async Task The_conversion_note_is_hidden_inside_the_block()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, Page);

        var note = document.Case("currency-selector--closed").QuerySelector("div.currency-selector > p.currency-selector__note")!;

        Assert.True(note.HasAttribute("hidden"));
        Assert.Equal("Converted from US dollars at today's European Central Bank rate.", note.TextContent);
    }

    [Fact]
    public async Task The_block_and_its_menu_write_no_id_attribute()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, Page);

        foreach (var caseName in new[] { "closed", "open" })
        {
            var block = document.Case("currency-selector--" + caseName).QuerySelector("div.currency-selector")!;
            Assert.Empty(block.QuerySelectorAll("[id]"));
        }
    }

    [Fact]
    public async Task The_converted_case_holds_two_data_elements_in_dollars()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, Page);

        var prices = document.Case("currency-selector--converted").QuerySelectorAll("data[data-currency-amount]");

        Assert.Equal(["$31.20", "$1,204.50"], prices.Select(price => price.TextContent));
        Assert.Equal(["31.20", "1204.50"], prices.Select(price => price.GetAttribute("data-currency-amount")));
        Assert.Equal(["31.20", "1204.50"], prices.Select(price => price.GetAttribute("value")));
    }

    [Fact]
    public async Task The_page_requires_the_menu_and_currency_scripts()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, Page);

        var sources = document.Document.QuerySelectorAll("script[type='module']").Select(script => script.GetAttribute("src")!).ToList();
        Assert.Contains(sources, source => source.StartsWith("/scripts/menu.js", StringComparison.Ordinal));
        Assert.Contains(sources, source => source.StartsWith("/scripts/currency.js", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("EUR")]
    [InlineData("PLN")]
    [InlineData("USD")]
    public async Task The_server_reads_and_writes_no_currency_cookie(string currencyCookie)
    {
        using var plainClient = factory.CreateClient();
        using var plainResponse = await plainClient.GetAsync(new Uri("/style-guide/currency-selector/", UriKind.Relative));
        var plainHtml = await plainResponse.Content.ReadAsStringAsync();

        using var cookieClient = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri("/style-guide/currency-selector/", UriKind.Relative));
        request.Headers.Add("Cookie", $"display-currency={currencyCookie}");
        using var cookieResponse = await cookieClient.SendAsync(request);
        var cookieHtml = await cookieResponse.Content.ReadAsStringAsync();

        Assert.Equal(plainHtml, cookieHtml);
        Assert.Contains("$31.20", cookieHtml, StringComparison.Ordinal);
        Assert.False(plainResponse.Headers.Contains("Set-Cookie"));
        Assert.False(cookieResponse.Headers.Contains("Set-Cookie"));
    }
}
