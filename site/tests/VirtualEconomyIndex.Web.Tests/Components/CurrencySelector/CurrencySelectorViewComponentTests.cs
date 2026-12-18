using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewComponents;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Components.CurrencySelector;

namespace VirtualEconomyIndex.Web.Tests.Components.CurrencySelector;

public sealed class CurrencySelectorViewComponentTests
{
    private static readonly IReadOnlyList<CurrencySelectorEntry> Currencies =
    [
        new("USD", "US dollar"),
        new("EUR", "Euro"),
    ];

    [Fact]
    public void Without_currencies_the_configured_codes_are_used_with_names_from_the_resources()
    {
        var model = BuildModel(CreateComponent("USD", "EUR", "XXX").Invoke());

        Assert.Equal(["USD", "EUR", "XXX"], model.Items.Select(item => item.Code));
        Assert.Equal(["US dollar", "Euro", "XXX"], model.Items.Select(item => item.Name));
    }

    [Fact]
    public void The_default_current_currency_is_us_dollars()
    {
        var model = BuildModel(CreateComponent("USD").Invoke(Currencies));

        Assert.Equal("USD", model.CurrentCode);
        Assert.Equal([true, false], model.Items.Select(item => item.IsCurrent));
    }

    [Fact]
    public void A_listed_current_currency_is_pressed_and_shown_in_the_trigger()
    {
        var model = BuildModel(CreateComponent("USD").Invoke(Currencies, "EUR"));

        Assert.Equal("EUR", model.CurrentCode);
        Assert.Equal([false, true], model.Items.Select(item => item.IsCurrent));
    }

    [Fact]
    public void A_current_currency_that_is_not_listed_is_treated_as_us_dollars()
    {
        var model = BuildModel(CreateComponent("USD").Invoke(Currencies, "PLN"));

        Assert.Equal("USD", model.CurrentCode);
    }

    [Theory]
    [InlineData(null, "Name")]
    [InlineData(" ", "Name")]
    [InlineData("EUR", "")]
    public void Rejects_an_entry_without_code_or_name(string? code, string? name)
    {
        var entries = new List<CurrencySelectorEntry> { new(code!, name!) };

        Assert.ThrowsAny<ArgumentException>(() => CreateComponent("USD").Invoke(entries));
    }

    private static CurrencySelectorViewComponent CreateComponent(params string[] codes) =>
        new(new FakeLocalizer(), Options.Create(new CurrencySelectorOptions { CurrencyCodes = [.. codes] }));

    private static CurrencySelectorViewModel BuildModel(IViewComponentResult result)
    {
        var viewResult = Assert.IsType<ViewViewComponentResult>(result);
        return Assert.IsType<CurrencySelectorViewModel>(viewResult.ViewData?.Model);
    }

    private sealed class FakeLocalizer : IStringLocalizer<CurrencySelectorViewComponent>
    {
        private static readonly Dictionary<string, string> Texts = new(StringComparer.Ordinal)
        {
            ["TriggerLabel"] = "Currency",
            ["ConversionNote"] = "Note",
            ["CurrencyUSD"] = "US dollar",
            ["CurrencyEUR"] = "Euro",
        };

        public LocalizedString this[string name] =>
            Texts.TryGetValue(name, out var value) ? new LocalizedString(name, value) : new LocalizedString(name, name, resourceNotFound: true);

        public LocalizedString this[string name, params object[] arguments] => this[name];

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
    }
}
