using System.Globalization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Calculators.FloatRange;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;
using VirtualEconomyIndex.Web.Pages.Tools.TradeUpCalculator;
using VirtualEconomyIndex.Web.Tests.Pages.Items.Variant;

namespace VirtualEconomyIndex.Web.Tests.Pages.Tools.TradeUpCalculator;

public sealed class TradeUpCalculatorModelTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 22, 9, 0, 0, TimeSpan.Zero);

    private const string Alpha = "alpha-input.field-tested:0.15:";
    private const string Beta = "beta-input.field-tested:0.15:";

    [Fact]
    public async Task The_worked_example_gives_every_number_of_the_specification()
    {
        var model = CreateModel(Compact([.. Enumerable.Repeat(Alpha, 7), .. Enumerable.Repeat(Beta, 3)]) + "&steam-fee=0");

        Assert.IsType<PageResult>(await model.OnGetAsync(CancellationToken.None));

        var result = model.Result!;
        Assert.Equal([35m, 35m, 10m, 10m, 10m], result.Outcomes.Select(outcome => outcome.ProbabilityPercent));
        Assert.All(result.Outcomes, outcome => Assert.Equal((0.1200m, WearBand.MinimalWear), (outcome.OutputFloat, outcome.WearBand)));
        Assert.Equal((1800, 2000, 200), (result.CostCents, result.ExpectedValueCents, result.ProfitCents));
        Assert.Equal(11.1m, decimal.Round(result.ReturnOnInvestmentPercent!.Value, 1));
        Assert.Equal(45m, result.ChanceOfProfitPercent);
        Assert.Equal("/cs2/tools/trade-up-calculator/", model.Metadata.CanonicalPath);
    }

    [Fact]
    public async Task Without_an_example_that_can_be_priced_the_form_is_empty_and_nothing_is_calculated()
    {
        var model = CreateModel(string.Empty, null, ("unpriced-input.field-tested", "0.2"), ("beta-input.field-tested", "0.9"));

        Assert.IsType<PageResult>(await model.OnGetAsync(CancellationToken.None));

        Assert.True(model.IsBlank);
        Assert.Equal(10, model.Rows.Count);
        Assert.True(model.ModelState.IsValid);
        Assert.Null(model.Result);
        Assert.All(model.Rows, row => Assert.True(row.IsEmpty));
    }

    [Fact]
    public async Task The_page_opens_with_the_first_example_that_has_a_price_for_everything()
    {
        var query = new FakeTradeUpContractQuery { InputPrice = 2.50m, LastPrice = null };
        var model = CreateModel(string.Empty, query, ("no-such-item", "0.2"), ("beta-input.field-tested", "0.15"), ("alpha-input.field-tested", "0.15"));

        Assert.IsType<PageResult>(await model.OnGetAsync(CancellationToken.None));

        Assert.True(model.IsBlank);
        Assert.True(model.ModelState.IsValid);
        Assert.Equal(["alpha-one", "alpha-two"], model.Outcomes.Select(outcome => outcome.Outcome.ItemKey));
        Assert.Equal(2500, model.Result!.CostCents);
    }

    [Theory]
    [InlineData("0.12", "minimal-wear")]
    [InlineData("0.2", "field-tested")]
    public async Task A_name_without_an_exterior_gets_the_one_of_its_float(string floatText, string expectedVariant)
    {
        var model = CreateModel($"?i1-variant=Bare | Input&i1-float={floatText}");

        var redirect = Assert.IsType<RedirectResult>(await model.OnGetAsync(CancellationToken.None));

        Assert.Contains($"?i1=bare-input.{expectedVariant}:{floatText}::10", redirect.Url, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_valid_form_is_redirected_to_the_short_link_with_empty_rows_filled_from_above()
    {
        var model = CreateModel(
            "?i1-variant=Named | Input (Field-Tested)&i1-float=0,155555555555&i2-float=0.2&i8-variant=beta-input.field-tested&i8-float=0.3&steam-fee=0");

        var redirect = Assert.IsType<RedirectResult>(await model.OnGetAsync(CancellationToken.None));

        Assert.False(redirect.Permanent);
        Assert.Equal(
            "/cs2/tools/trade-up-calculator/?i1=named-input.field-tested:0.155555::1&i2=named-input.field-tested:0.2::6&i3=beta-input.field-tested:0.3::3&steam-fee=0",
            redirect.Url);
    }

    [Fact]
    public async Task An_empty_price_is_the_reference_price()
    {
        var model = CreateModel(Compact(Enumerable.Repeat("alpha-input.field-tested:0.2:", 10)));

        await model.OnGetAsync(CancellationToken.None);

        Assert.Equal(1800, model.Result!.CostCents);
    }

    [Fact]
    public async Task The_steam_fee_lowers_the_result_prices_only_and_is_on_until_switched_off()
    {
        var model = CreateModel(Compact(Enumerable.Repeat(Alpha, 10)));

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
    [InlineData("classified-input.field-tested:0.15:", "i10-variant", "All ten items must have the same rarity.")]
    [InlineData("stattrak-input.field-tested:0.15:", "i10-variant", "Use only StatTrak or only normal items.")]
    [InlineData("souvenir-input.field-tested:0.15:", "i10-variant", "Souvenir items cannot be traded up.")]
    [InlineData("covert-input.field-tested:0.15:", "i10-variant", "All ten items must have the same rarity.")]
    [InlineData("lonely-input.field-tested:0.15:", "i10-variant", "The Sample Collection 3 has no skin one rarity higher, so its items cannot be traded up.")]
    [InlineData("no-such-item.field-tested:0.15:", "i10-variant", "Row 10: we do not know this skin.")]
    [InlineData("case.standard:0.15:", "i10-variant", "Row 10: this item cannot go into a trade-up, because it has no collection, no rarity or no float.")]
    [InlineData("alpha-input.field-tested:0.01:", "i10-float", "Row 10: the float must be from 0.06 to 0.80 for this item.")]
    [InlineData("alpha-input.field-tested:abc:", "i10-float", "Row 10: enter a float from 0 to 1, for example 0.12.")]
    [InlineData("alpha-input.field-tested:0.12:", "i10-float", "Row 10: a float like this is Minimal Wear, not Field-Tested.")]
    [InlineData("unpriced-input.field-tested:0.2:", "i10-variant", "Row 10: we have no price for this skin right now.")]
    [InlineData("free-input.field-tested:0.2:", "i10-variant", "Row 10: we have no price for this skin right now.")]
    public async Task Each_problem_is_named_beside_its_row(string lastRow, string field, string message)
    {
        var model = CreateModel(Compact([.. Enumerable.Repeat(Alpha, 9), lastRow]));

        Assert.IsType<PageResult>(await model.OnGetAsync(CancellationToken.None));

        Assert.Equal(message, model.ErrorFor(field));
        Assert.Null(model.Result);
    }

    [Fact]
    public async Task Ten_covert_inputs_are_refused_with_the_reason_only()
    {
        var model = CreateModel(Compact(Enumerable.Repeat("covert-input.field-tested:0.15:", 10)));

        await model.OnGetAsync(CancellationToken.None);

        var error = Assert.Single(model.ModelState.SelectMany(entry => entry.Value!.Errors));
        Assert.Equal("Covert items are not supported yet: the 2025 trade-up rule for knives and gloves is not confirmed.", error.ErrorMessage);
    }

    [Fact]
    public async Task A_mistake_in_a_row_that_fills_the_others_is_named_once()
    {
        var model = CreateModel("?i1-variant=alpha-input.field-tested&i1-float=0.9");

        await model.OnGetAsync(CancellationToken.None);

        Assert.Equal("i1-float", Assert.Single(model.ModelState, entry => entry.Value!.Errors.Count > 0).Key);
    }

    [Fact]
    public async Task Rows_without_anything_above_ask_for_the_first_skin()
    {
        var model = CreateModel("?i1-variant=&i2-variant=alpha-input.field-tested&i2-float=0.2");

        Assert.IsType<PageResult>(await model.OnGetAsync(CancellationToken.None));

        Assert.Equal("Enter a skin in the first row.", model.ErrorFor("i1-variant"));
    }

    [Fact]
    public async Task A_group_gives_one_of_its_skins_to_another()
    {
        var model = CreateModel("?i1=alpha-input.field-tested:0.15::7&i2=beta-input.field-tested:0.15::3");

        await model.OnGetAsync(CancellationToken.None);

        Assert.Equal([7, 3], model.Groups.Select(group => group.Count));
        Assert.Equal("?i1=alpha-input.field-tested:0.15::6&i2=beta-input.field-tested:0.15::4", model.AddressWithOneMore(model.Groups[1]));
        Assert.Equal("?i1=alpha-input.field-tested:0.15::8&i2=beta-input.field-tested:0.15::2", model.AddressWithOneLess(model.Groups[1]));
    }

    [Fact]
    public async Task A_gain_that_one_odd_listing_makes_is_offered_neither_as_the_example_nor_by_the_button()
    {
        var confirmed = CreateModel(string.Empty, OfferedAt(highestAlphaPrice: 31m));
        await confirmed.OnGetAsync(CancellationToken.None);
        Assert.True(confirmed.Result!.ProfitCents > 0);
        Assert.Equal("alpha-input", confirmed.Groups[0].Row.Item!.ItemSlug);
        Assert.NotNull(confirmed.SurpriseAddress);

        var odd = CreateModel(string.Empty, OfferedAt(highestAlphaPrice: 90m));
        await odd.OnGetAsync(CancellationToken.None);
        Assert.Null(odd.Result);
        Assert.Null(odd.SurpriseAddress);
        Assert.NotEmpty(odd.Strip!.Items);
    }

    [Fact]
    public async Task A_skin_without_a_price_keeps_its_slider()
    {
        var model = CreateModel("?i1=alpha-input.field-tested:0.15::9&i2=unpriced-input.field-tested:0.2::1");

        await model.OnGetAsync(CancellationToken.None);

        Assert.Null(model.Result);
        Assert.Equal([9, 1], model.Groups.Select(group => group.Count));
    }

    [Fact]
    public async Task A_price_in_an_earlier_link_gives_way_to_the_one_of_today()
    {
        var model = CreateModel("?i1=alpha-input.field-tested:0.15:9.99:10");

        await model.OnGetAsync(CancellationToken.None);

        Assert.Equal(1800, model.Result!.CostCents);
        Assert.Equal("?i1=alpha-input.field-tested:0.15::10", model.AddressWithSteamFee(true));
    }

    /// <summary>Ten of the alpha skin pay off when its best result is worth $30 on every marketplace.</summary>
    private static FakeTradeUpContractQuery OfferedAt(decimal highestAlphaPrice)
    {
        TradeUpContractVariantReadModel Variant(decimal amount, decimal highest) => new(Exterior.FieldTested, false, new PriceReadModel(amount, "USD", null, null, Now.UtcDateTime))
        {
            Evidence = new TradeUpPriceEvidence(2, amount, highest),
        };
        var skin = FakeTradeUpContractQuery.Input("alpha-input", 1);
        return new FakeTradeUpContractQuery
        {
            Offered = new TradeUpContractReadModel(
                [skin with { ReferencePrice = new PriceReadModel(1.70m, "USD", null, null, Now.UtcDateTime), Evidence = new TradeUpPriceEvidence(2, 1.70m, 1.75m) }],
                [
                    FakeTradeUpContractQuery.Candidate("alpha-one", 1, 30m) with { Variants = [Variant(30m, highestAlphaPrice)] },
                    FakeTradeUpContractQuery.Candidate("alpha-two", 1, 12m) with { Variants = [Variant(12m, 12m)] },
                ]),
        };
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

    private static TradeUpCalculatorModel CreateModel(string queryString, FakeTradeUpContractQuery? query = null, params (string Name, string FloatValue)[] examples)
    {
        var settings = new TradeUpCalculatorOptions { CovertRarityName = "Covert", Rarities = { "Restricted" }, ExampleCounts = { 10 } };
        foreach (var (name, floatValue) in examples)
        {
            settings.Examples.Add(new TradeUpExampleOptions { Name = name, FloatValue = floatValue });
        }

        var services = new ServiceCollection().AddLogging().AddLocalization(options => options.ResourcesPath = "Resources").BuildServiceProvider();
        var context = ToolTestSupport.Context(
            new FakeGameListQuery(),
            services.GetRequiredService<IStringLocalizerFactory>(),
            services.GetRequiredService<IStringLocalizer<ToolShared>>(),
            [new TradeUpCalculatorToolDescriptor()]);
        var contracts = query ?? new FakeTradeUpContractQuery();
        return new TradeUpCalculatorModel(
            context,
            contracts,
            new TradeUpOffers(contracts, new FakeGameListQuery(), new ToolTestSupport.NoCache(), Options.Create(settings), new FakeTimeProvider(Now)),
            services.GetRequiredService<IStringLocalizer<TradeUpCalculatorModel>>(),
            new DisplayFormatter(services.GetRequiredService<IStringLocalizer<DisplayFormatter>>(), Options.Create(new Web.Components.Formatting.FreshnessOptions())),
            Options.Create(settings),
            Options.Create(new SteamMarketFeeOptions()),
            new FakeItemPictureColour())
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
