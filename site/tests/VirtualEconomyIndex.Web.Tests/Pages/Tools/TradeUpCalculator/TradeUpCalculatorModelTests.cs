using VirtualEconomyIndex.Web.Tests.Pages.Methodology.Pages;
using System.Globalization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Calculators.FloatRange;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;
using VirtualEconomyIndex.Web.Pages.Tools.TradeUpCalculator;

namespace VirtualEconomyIndex.Web.Tests.Pages.Tools.TradeUpCalculator;

public sealed class TradeUpCalculatorModelTests
{
    private const string Alpha = "alpha-input.field-tested:0.12:1.80";
    private const string Beta = "beta-input.field-tested:0.12:1.80";

    [Fact]
    public async Task The_worked_example_gives_every_number_of_the_specification()
    {
        var model = CreateModel(Compact([.. Enumerable.Repeat(Alpha, 7), .. Enumerable.Repeat(Beta, 3)]));

        Assert.IsType<PageResult>(await model.OnGetAsync(CancellationToken.None));

        var result = model.Result!;
        Assert.Equal([35m, 35m, 10m, 10m, 10m], result.Outcomes.Select(outcome => outcome.ProbabilityPercent));
        Assert.All(result.Outcomes, outcome => Assert.Equal((0.0960m, WearBand.MinimalWear), (outcome.OutputFloat, outcome.WearBand)));
        Assert.Equal((1800, 2000, 200), (result.CostCents, result.ExpectedValueCents, result.ProfitCents));
        Assert.Equal(11.1m, decimal.Round(result.ReturnOnInvestmentPercent!.Value, 1));
        Assert.Equal(45m, result.ChanceOfProfitPercent);
        Assert.All(model.Outcomes, outcome => Assert.NotNull(outcome.ObservedAt));
        Assert.Equal("/cs2/tools/trade-up-calculator/", model.Metadata.CanonicalPath);
    }

    [Fact]
    public async Task Without_a_query_string_the_form_is_empty_and_nothing_is_calculated()
    {
        var model = CreateModel(string.Empty);

        Assert.IsType<PageResult>(await model.OnGetAsync(CancellationToken.None));

        Assert.True(model.IsBlank);
        Assert.Equal(10, model.Rows.Count);
        Assert.True(model.ModelState.IsValid);
        Assert.Null(model.Result);
    }

    [Fact]
    public async Task A_valid_form_is_redirected_to_the_short_link_with_empty_rows_filled_from_above()
    {
        var model = CreateModel(
            "?i1-variant=Named | Input (Field-Tested)&i1-float=0,155555555555&i1-price=$1,8&i2-float=0.2&i8-variant=beta-input.field-tested&i8-float=0.3&fill-rows=1&steam-fee=1");

        var redirect = Assert.IsType<RedirectResult>(await model.OnGetAsync(CancellationToken.None));

        Assert.False(redirect.Permanent);
        Assert.StartsWith(
            "/cs2/tools/trade-up-calculator/?i1=named-input.field-tested:0.155555:1.8&i2=named-input.field-tested:0.2:1.8&i3=named-input.field-tested:0.2:1.8&",
            redirect.Url,
            StringComparison.Ordinal);
        Assert.EndsWith("&i10=beta-input.field-tested:0.3:&stattrak=0&steam-fee=1#trade-up-result", redirect.Url, StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_empty_price_is_the_reference_price()
    {
        var model = CreateModel(Compact(Enumerable.Repeat("alpha-input.field-tested:0.2:", 10)));

        await model.OnGetAsync(CancellationToken.None);

        Assert.Equal(2500, model.Result!.CostCents);
    }

    [Fact]
    public async Task The_steam_fee_lowers_the_result_prices_only()
    {
        var model = CreateModel(Compact(Enumerable.Repeat(Alpha, 10)) + "&steam-fee=1");

        await model.OnGetAsync(CancellationToken.None);

        Assert.Equal(1800, model.Result!.CostCents);
        Assert.Equal([2609, 1044], model.Result.Outcomes.Select(outcome => outcome.PriceCents!.Value));
    }

    [Fact]
    public async Task An_outcome_without_a_price_hides_the_expected_value_but_not_the_odds()
    {
        var model = CreateModel(Compact(Enumerable.Repeat(Beta, 10)), new FakeTradeUpContractQuery { LastPrice = null });

        await model.OnGetAsync(CancellationToken.None);

        Assert.Equal(1, model.Result!.UnpricedOutcomeCount);
        Assert.Null(model.Result.ExpectedValueCents);
        Assert.Equal(3, model.Outcomes.Count);
    }

    [Theory]
    [InlineData("classified-input.field-tested:0.12:1.80", "i10-variant", "All ten items must have the same rarity.")]
    [InlineData("stattrak-input.field-tested:0.12:1.80", "i10-variant", "Use only StatTrak or only normal items.")]
    [InlineData("souvenir-input.field-tested:0.12:1.80", "i10-variant", "Souvenir items cannot be traded up.")]
    [InlineData("covert-input.field-tested:0.12:1.80", "i10-variant", "All ten items must have the same rarity.")]
    [InlineData("lonely-input.field-tested:0.12:1.80", "i10-variant", "The Sample Collection 3 has no skin one rarity higher, so its items cannot be traded up.")]
    [InlineData("no-such-item.field-tested:0.12:1.80", "i10-variant", "Row 10: we do not know this item, or it cannot go into a trade-up. Enter the full name with its exterior.")]
    [InlineData(":0.12:1.80", "i10-variant", "Row 10: enter a skin.")]
    [InlineData("alpha-input.field-tested:0.01:1.80", "i10-float", "Row 10: the float must be from 0.06 to 0.80 for this item.")]
    [InlineData("alpha-input.field-tested:abc:1.80", "i10-float", "Row 10: enter a float from 0 to 1, for example 0.12.")]
    [InlineData("alpha-input.field-tested:0.12:", "i10-float", "Row 10: a float like this is Minimal Wear, not Field-Tested. Change the skin or enter the price yourself.")]
    [InlineData("alpha-input.field-tested:0.12:0", "i10-price", "Row 10: enter a price of at least 0.01, for example 1.80.")]
    [InlineData("alpha-input.field-tested:0.12:-5", "i10-price", "Row 10: enter a price of at least 0.01, for example 1.80.")]
    [InlineData("unpriced-input.field-tested:0.2:", "i10-price", "Row 10: we have no reference price for this item right now. Enter the price yourself.")]
    [InlineData("free-input.field-tested:0.2:", "i10-price", "Row 10: we have no reference price for this item right now. Enter the price yourself.")]
    public async Task Each_problem_is_named_beside_its_row(string lastRow, string field, string message)
    {
        // The row without an item is only possible when rows are not filled from above, which is how the form sends it.
        var model = lastRow[0] == ':'
            ? CreateModel(Form([.. Enumerable.Repeat(Alpha, 9), lastRow]))
            : CreateModel(Compact([.. Enumerable.Repeat(Alpha, 9), lastRow]));

        Assert.IsType<PageResult>(await model.OnGetAsync(CancellationToken.None));

        Assert.Equal(message, model.ErrorFor(field));
        Assert.Null(model.Result);
    }

    [Fact]
    public async Task Ten_covert_inputs_are_refused_with_the_reason_only()
    {
        var model = CreateModel(Compact(Enumerable.Repeat("covert-input.field-tested:0.12:1.80", 10)));

        await model.OnGetAsync(CancellationToken.None);

        var error = Assert.Single(model.ModelState.SelectMany(entry => entry.Value!.Errors));
        Assert.Equal("Covert items are not supported yet: the 2025 trade-up rule for knives and gloves is not confirmed.", error.ErrorMessage);
    }

    [Fact]
    public async Task A_mistake_in_a_row_that_fills_the_others_is_named_once()
    {
        var model = CreateModel("?i1-variant=alpha-input.field-tested&i1-float=0.9&fill-rows=1");

        await model.OnGetAsync(CancellationToken.None);

        Assert.Equal("i1-float", Assert.Single(model.ModelState, entry => entry.Value!.Errors.Count > 0).Key);
    }

    [Fact]
    public async Task Nine_rows_without_filling_ask_for_the_tenth()
    {
        var model = CreateModel(Form([.. Enumerable.Repeat(Alpha, 9)]));

        Assert.IsType<PageResult>(await model.OnGetAsync(CancellationToken.None));

        Assert.Equal("Fill all ten rows.", model.ErrorFor("i10-variant"));
    }

    [Fact]
    public async Task A_link_that_says_stattrak_with_normal_items_is_refused()
    {
        var model = CreateModel(Compact(Enumerable.Repeat(Alpha, 10)) + "&stattrak=1");

        await model.OnGetAsync(CancellationToken.None);

        Assert.Equal("Use only StatTrak or only normal items.", model.ErrorFor("i1-variant"));
    }

    private static string Compact(IEnumerable<string> rows) =>
        "?" + string.Join('&', rows.Select((row, index) => string.Create(CultureInfo.InvariantCulture, $"i{index + 1}={row}")));

    private static string Form(IReadOnlyList<string> rows) =>
        "?" + string.Join('&', rows.Select((row, index) =>
        {
            var parts = row.Split(':');
            return string.Create(CultureInfo.InvariantCulture, $"i{index + 1}-variant={parts[0]}&i{index + 1}-float={parts[1]}&i{index + 1}-price={parts[2]}");
        }));

    private static TradeUpCalculatorModel CreateModel(string queryString, FakeTradeUpContractQuery? query = null)
    {
        var services = new ServiceCollection().AddLogging().AddLocalization(options => options.ResourcesPath = "Resources").BuildServiceProvider();
        var context = new ToolPageContext(
            new ToolCatalogue([new TradeUpCalculatorToolDescriptor()]),
            new FakeGameListQuery(),
            services.GetRequiredService<IStringLocalizerFactory>(),
            services.GetRequiredService<IStringLocalizer<ToolShared>>(),
            new MethodologyTestSupport.FakeWebPageNodeBuilder());
        return new TradeUpCalculatorModel(
            context,
            query ?? new FakeTradeUpContractQuery(),
            services.GetRequiredService<IStringLocalizer<TradeUpCalculatorModel>>(),
            new DisplayFormatter(services.GetRequiredService<IStringLocalizer<DisplayFormatter>>(), Options.Create(new FreshnessOptions())),
            Options.Create(new TradeUpCalculatorOptions { CovertRarityName = "Covert" }),
            Options.Create(new SteamMarketFeeOptions()))
        {
            GameSlug = "cs2",
            PageContext = new PageContext
            {
                HttpContext = new DefaultHttpContext { Request = { QueryString = new QueryString(queryString.Replace(" ", "%20", StringComparison.Ordinal)) } },
                ViewData = new ViewDataDictionary(new EmptyModelMetadataProvider(), new ModelStateDictionary()),
            },
        };
    }

    private sealed class FakeGameListQuery : IGameListQuery
    {
        public Task<GameListReadModel> GetAsync(CancellationToken cancellationToken) =>
            Task.FromResult(new GameListReadModel([new GameListEntryReadModel(1, "cs2", "Counter-Strike 2", "CS2", 10)]));
    }
}
