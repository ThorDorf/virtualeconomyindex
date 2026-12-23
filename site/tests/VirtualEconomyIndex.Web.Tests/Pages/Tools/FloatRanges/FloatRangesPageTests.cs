using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Web.Tests.Pages.Items.Variant;

namespace VirtualEconomyIndex.Web.Tests.Pages.Tools.FloatRanges;

[Trait("Category", "Integration")]
public sealed class FloatRangesPageTests
{
    private const string PagePath = "/cs2/tools/float-ranges/";

    [Fact]
    public async Task The_page_opens_with_the_first_wear_that_has_a_price()
    {
        using var host = HostWith(Redline());

        var document = await host.GetAsync(PagePath);

        Assert.Equal("$60.00", document.Answer());
        Assert.Equal(
            [("Minimal Wear 0.1 to 0.15", "$60.00"), ("Field-Tested 0.15 to 0.38", "$31.20"), ("Well-Worn 0.38 to 0.45", "$25.00"), ("Battle-Scarred 0.45 to 0.7", "$20.00")],
            document.Lines());
        Assert.Equal(4, document.QuerySelectorAll(".wear-slider__band").Length);
        Assert.Equal(("0.1", "0.7"), (document.QuerySelector("#float")!.GetAttribute("min"), document.QuerySelector("#float")!.GetAttribute("max")));
        Assert.NotNull(document.QuerySelector("#tool-item a[href='/cs2/items/ak-47-redline/']"));
    }

    [Theory]
    [InlineData("0.15", "Field-Tested", "$31.20", "0.15")]
    [InlineData("0.05", "Minimal Wear", "$60.00", "0.1")]
    [InlineData("0.99", "Battle-Scarred", "$20.00", "0.7")]
    [InlineData("x", "Minimal Wear", "$60.00", "0.125")]
    public async Task A_float_gives_its_wear_and_price_and_stays_inside_the_range(string value, string wear, string price, string shown)
    {
        using var host = HostWith(Redline());

        var document = await host.GetAsync(PagePath + "?item=ak-47-redline&float=" + value);

        Assert.Equal(price, document.Answer());
        Assert.StartsWith(wear, document.AnswerText(), StringComparison.Ordinal);
        Assert.StartsWith(wear, ToolPageReader.Collapse(document.QuerySelector(".tool-rows__line[aria-current]")!.TextContent), StringComparison.Ordinal);
        Assert.Equal(shown, document.FieldValue("float"));
    }

    [Fact]
    public async Task An_item_that_is_unknown_or_has_no_range_is_explained()
    {
        using var unknown = HostWith(null);
        using var withoutRange = HostWith(VariantTestSupport.StandardItem());

        foreach (var host in new[] { unknown, withoutRange })
        {
            var document = await host.GetAsync(PagePath + "?item=ak-47-redline");
            Assert.Null(document.Answer());
            Assert.Contains("This item has no wear", document.AnswerText(), StringComparison.Ordinal);
        }
    }

    private static ToolPageHost HostWith(ItemPageReadModel? item) => new(services =>
    {
        services.RemoveAll<IItemPageQuery>();
        services.AddSingleton<IItemPageQuery>(new VariantTestSupport.FakeItemPageQuery(item));
    });

    private static ItemPageReadModel Redline()
    {
        var item = VariantTestSupport.MakeItem(
            Version(1, Exterior.MinimalWear, 900m, isStatTrak: true),
            Version(2, Exterior.MinimalWear, 60m),
            Version(3, Exterior.FieldTested, 31.20m),
            Version(4, Exterior.WellWorn, 25m),
            Version(5, Exterior.BattleScarred, 20m));
        return item with { Item = item.Item with { AttributesJson = GameAttributeSerializer.Serialize(new CounterStrike2ItemAttributes("AK-47", "Redline", 0.10m, 0.70m)) } };
    }

    private static ItemPageVariantReadModel Version(int identifier, Exterior exterior, decimal price, bool isStatTrak = false) =>
        VariantTestSupport.MakeVariant(identifier, "version-" + identifier, exterior.ToString(), null) with
        {
            AttributesJson = GameAttributeSerializer.Serialize(new CounterStrike2VariantAttributes(exterior, isStatTrak, false)),
            ReferencePrice = VariantTestSupport.Price(price, null) with { ObservedAtUtc = DateTime.UtcNow },
        };
}
