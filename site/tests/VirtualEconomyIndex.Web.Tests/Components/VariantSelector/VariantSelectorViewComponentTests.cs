using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewComponents;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.VariantSelector;

namespace VirtualEconomyIndex.Web.Tests.Components.VariantSelector;

public sealed class VariantSelectorViewComponentTests
{
    private static VariantSelectorViewComponent Create() =>
        new(new KeyLocalizer<VariantSelectorViewComponent>(), new DisplayFormatter(new KeyLocalizer<DisplayFormatter>(), Options.Create(new FreshnessOptions())));

    private static VariantSelectorViewModel Model(IViewComponentResult result) =>
        Assert.IsType<VariantSelectorViewModel>(Assert.IsType<ViewViewComponentResult>(result).ViewData!.Model);

    [Fact]
    public void Rejects_a_missing_list_of_variants()
    {
        Assert.Throws<ArgumentNullException>(() => Create().Invoke(null!));
    }

    [Fact]
    public void Rejects_the_same_quality_and_exterior_twice()
    {
        var variants = new[]
        {
            new VariantCell(VariantQuality.Normal, VariantExterior.FactoryNew, 1m, "/a/", true),
            new VariantCell(VariantQuality.Normal, VariantExterior.FactoryNew, 2m, "/b/", true),
        };

        Assert.Throws<ArgumentException>(() => Create().Invoke(variants));
    }

    [Fact]
    public void A_quality_without_variants_has_no_row_and_the_cells_follow_the_exterior_order()
    {
        var variants = new[]
        {
            new VariantCell(VariantQuality.Souvenir, VariantExterior.WellWorn, 5m, "/s-ww/", true),
        };

        var model = Model(Create().Invoke(variants));

        var row = Assert.Single(model.QualityRows);
        Assert.Equal("QualitySouvenir", row.Header);
        Assert.Equal(5, row.Cells.Count);
        Assert.Equal([false, false, false, true, false], row.Cells.Select(cell => cell.IsLink));
        Assert.Equal(["QualitySouvenir"], model.QualityHeaders);
    }

    [Fact]
    public void A_variant_that_is_unavailable_or_has_no_url_is_printed_without_a_link()
    {
        var variants = new[]
        {
            new VariantCell(VariantQuality.Normal, VariantExterior.FactoryNew, 5m, "/a/", false),
            new VariantCell(VariantQuality.Normal, VariantExterior.MinimalWear, 5m, null, true),
            new VariantCell(VariantQuality.Normal, VariantExterior.FieldTested, 5m, "/c/", true),
        };

        var cells = Model(Create().Invoke(variants)).QualityRows[0].Cells;

        Assert.False(cells[0].IsLink);
        Assert.Null(cells[0].PriceText);
        Assert.False(cells[1].IsLink);
        Assert.NotNull(cells[1].PriceText);
        Assert.True(cells[2].IsLink);
    }

    [Fact]
    public void Only_an_available_variant_with_the_matching_url_is_current_and_only_once()
    {
        var variants = new[]
        {
            new VariantCell(VariantQuality.Normal, VariantExterior.FactoryNew, 5m, "/a/", true),
            new VariantCell(VariantQuality.StatTrak, VariantExterior.FactoryNew, 6m, "/a/", true),
        };

        var model = Model(Create().Invoke(variants, "/a/"));

        Assert.Equal(1, model.QualityRows.SelectMany(row => row.Cells).Count(cell => cell.IsCurrent));
        Assert.Equal(1, model.ExteriorRows.SelectMany(row => row.Cells).Count(cell => cell.IsCurrent));
        Assert.True(model.QualityRows[0].Cells[0].IsCurrent);
        Assert.Equal(0, Model(Create().Invoke(variants, "/other/")).QualityRows.SelectMany(row => row.Cells).Count(cell => cell.IsCurrent));
    }

    private sealed class KeyLocalizer<T> : IStringLocalizer<T>
    {
        public LocalizedString this[string name] => new(name, name);

        public LocalizedString this[string name, params object[] arguments] => new(name, name);

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
    }
}
