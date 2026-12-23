using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Web.Tests.Pages.Items.Variant;

namespace VirtualEconomyIndex.Web.Tests.Pages.Tools.FloatRanges;

[Trait("Category", "Integration")]
public sealed class FloatRangesPageTests : IDisposable
{
    private const string PagePath = "/cs2/tools/float-ranges/";

    private readonly ToolPageHost host = new();

    public void Dispose() => host.Dispose();

    [Fact]
    public async Task The_bare_page_shows_all_five_exteriors()
    {
        var document = await host.GetAsync(PagePath);

        Assert.Equal(["0.00", "0.07", "7.0%"], document.ResultRow("Factory New"));
        Assert.Equal(["0.07", "0.15", "8.0%"], document.ResultRow("Minimal Wear"));
        Assert.Equal(["0.15", "0.38", "23.0%"], document.ResultRow("Field-Tested"));
        Assert.Equal(["0.38", "0.45", "7.0%"], document.ResultRow("Well-Worn"));
        Assert.Equal(["0.45", "1.00", "55.0%"], document.ResultRow("Battle-Scarred"));
    }

    [Fact]
    public async Task The_worked_example_gives_its_published_numbers()
    {
        var document = await host.GetAsync(PagePath + "?minimum=0.10&maximum=0.70&float=0.1500");

        Assert.Equal(["0.10", "0.15", "8.3%"], document.ResultRow("Minimal Wear"));
        Assert.Equal(["0.15", "0.38", "38.3%"], document.ResultRow("Field-Tested"));
        Assert.Equal(["0.38", "0.45", "11.7%"], document.ResultRow("Well-Worn"));
        Assert.Equal(["0.45", "0.70", "41.7%"], document.ResultRow("Battle-Scarred"));
        Assert.Equal(4, document.QuerySelectorAll("output tbody tr").Length);
        Assert.Contains("A float of 0.1500 is Field-Tested", document.Results(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_float_on_the_upper_end_of_the_range_is_named_although_its_exterior_has_no_part_of_the_range()
    {
        var document = await host.GetAsync(PagePath + "?minimum=0.00&maximum=0.07&float=0.07");

        Assert.Equal("Minimal Wear", document.QuerySelector(".calculator__answer-value")!.TextContent);
        Assert.Empty(document.QuerySelectorAll(".calculator__facts dd"));
    }

    [Theory]
    [InlineData("minimum=abc", "minimum")]
    [InlineData("minimum=1", "minimum")]
    [InlineData("maximum=1.5", "maximum")]
    [InlineData("minimum=0.5&maximum=0.5", "maximum")]
    [InlineData("minimum=0.10&maximum=0.70&float=0.05", "float")]
    [InlineData("float=x", "float")]
    public async Task A_wrong_input_marks_its_field_and_shows_no_result(string query, string fieldName)
    {
        var document = await host.GetAsync(PagePath + "?" + query);

        Assert.Equal([fieldName], document.InvalidFields());
        Assert.Empty(document.QuerySelectorAll("output table"));
    }

    [Fact]
    public async Task A_chosen_item_gives_its_own_range_and_the_price_of_each_exterior()
    {
        using var itemHost = HostWith(Redline());

        var document = await itemHost.GetAsync(PagePath + "?item=AK-47+%7C+Redline&minimum=0&maximum=1&float=0.15");

        Assert.Equal(["0.10", "0.15", "8.3%", "$60.00"], document.ResultRow("Minimal Wear"));
        Assert.Equal(["0.15", "0.38", "38.3%", "$31.20"], document.ResultRow("Field-Tested"));
        Assert.Equal(["0.38", "0.45", "11.7%", "$25.00"], document.ResultRow("Well-Worn"));
        Assert.Equal(["0.45", "0.70", "41.7%", "$20.00"], document.ResultRow("Battle-Scarred"));
        Assert.Contains("A float of 0.1500 is Field-Tested", document.Results(), StringComparison.Ordinal);
        Assert.NotNull(document.QuerySelector("output a[href='/cs2/items/ak-47-redline/']"));
        Assert.Equal("0.10", document.QuerySelector("#minimum[readonly]")!.GetAttribute("value"));
        Assert.Equal("0.70", document.QuerySelector("#maximum[readonly]")!.GetAttribute("value"));
    }

    [Fact]
    public async Task An_item_that_is_unknown_or_has_no_range_marks_the_item_field()
    {
        using var unknown = HostWith(null);
        using var withoutRange = HostWith(VariantTestSupport.StandardItem());

        foreach (var itemHost in new[] { unknown, withoutRange })
        {
            var document = await itemHost.GetAsync(PagePath + "?item=ak-47-redline");
            Assert.Equal(["item"], document.InvalidFields());
            Assert.Empty(document.QuerySelectorAll("output table"));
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
