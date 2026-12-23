using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Components.ItemShowroom;
using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Tests.Hosting;
using VirtualEconomyIndex.Web.Tests.Styles;
using VirtualEconomyIndex.Worker.Jobs.RuneScapeCatalogueImportJob;

namespace VirtualEconomyIndex.Web.Tests.Pages.ItemPriceLists.List;

/// <summary>The party hats of RuneScape 3 with the shipped configuration and texts, and made up prices.</summary>
public sealed class ItemPriceListShowroomBuilderTests : IDisposable
{
    private static readonly DateOnly LastDate = new(2026, 12, 21);

    private readonly HostingWebApplicationFactory factory = new();

    public void Dispose() => factory.Dispose();

    [Fact]
    public async Task Each_hat_has_a_stage_in_its_own_colour_with_what_its_price_buys()
    {
        var showroom = await BuildAsync("rs3", Row("Bond", 100m), Row("White partyhat", 250m), Row("Blue partyhat", 58_450m), Row("Black partyhat", 4_099m));

        Assert.NotNull(showroom);
        Assert.Equal("Party hats", showroom.Label);
        Assert.Equal(["Blue partyhat", "White partyhat", "Black partyhat"], showroom.Stages.Select(stage => stage.Name));
        Assert.All(showroom.Stages, stage => Assert.Equal("Rare item prices", stage.Kind));
        var blue = showroom.Stages[0];
        Assert.Equal("One blue partyhat buys 584 bonds. That is 29 years of membership.", blue.Lead);
        Assert.Equal("58,450", blue.Number);
        Assert.Equal(9, blue.Tint);
        Assert.Equal("/items/blue-partyhat/", blue.ActionUrl);
        Assert.Equal("One white partyhat buys 2 bonds.", showroom.Stages[1].Lead);
        Assert.Null(showroom.Stages[1].Tint);
        Assert.Equal("One black partyhat buys 40 bonds. That is 2 years of membership.", showroom.Stages[2].Lead);
    }

    [Fact]
    public async Task A_hat_without_a_page_or_a_line_is_left_out_and_one_alone_is_no_showroom()
    {
        var hidden = Row("White partyhat", 250m) with { UrlPath = null };
        var young = Row("Red partyhat", 250m) with { Closes = [] };

        Assert.Null(await BuildAsync("rs3", Row("Blue partyhat", 500m), hidden, young));

        var withoutBond = await BuildAsync("rs3", Row("Blue partyhat", 500m), Row("Green partyhat", 300m), hidden, young);
        Assert.Equal(2, withoutBond!.Stages.Count);
        Assert.All(withoutBond.Stages, stage => Assert.Null(stage.Lead));
    }

    [Theory]
    [InlineData(58_450, "58,450", 58_450)]
    [InlineData(99_999, "99,999", 99_999)]
    [InlineData(250_000, "250.0K", 250)]
    [InlineData(999_960, "1.0M", 0.99996)]
    [InlineData(81_799_999_999, "81.8B", 81.799999999)]
    public async Task A_large_price_and_its_line_stand_in_the_same_short_unit(long price, string number, double lastPoint)
    {
        var showroom = await BuildAsync("rs3", Row("Blue partyhat", price), Row("Green partyhat", 300m));

        var stage = showroom!.Stages[0];
        Assert.Equal(number, stage.Number);
        Assert.Equal("gp", stage.Unit);
        Assert.Equal((decimal)lastPoint, stage.Points![^1].Value);
        Assert.Equal(number, stage.Points[^1].Value.ToString("N" + stage.PointFormat!.Decimals, CultureInfo.InvariantCulture) + stage.PointFormat.Suffix);
    }

    [Fact]
    public async Task A_game_without_famous_items_has_no_showroom() => Assert.Null(await BuildAsync("osrs", Row("Blue partyhat", 500m), Row("Green partyhat", 300m)));

    [Fact]
    public void Every_drawing_named_in_the_configuration_exists_and_every_showroom_item_has_one()
    {
        var pictures = factory.Services.GetRequiredService<IOptionsMonitor<RuneScapeCatalogueImportJobOptions>>().Get("RuneScape3").Pictures;
        var tints = factory.Services.GetRequiredService<IOptions<ItemPageOptions>>().Value.PictureTints;
        var game = factory.Services.GetRequiredService<IOptions<ItemPriceListOptions>>().Value.Games["rs3"];
        var webRoot = Path.Combine(RepositoryPaths.SiteDirectory(), "src", "VirtualEconomyIndex.Web", "wwwroot");

        Assert.All(pictures.Values, address => Assert.True(File.Exists(webRoot + address), address));
        Assert.All(tints.Keys, address => Assert.Contains(address, pictures.Values));
        Assert.All(game.Showroom!.ItemNames, name => Assert.True(pictures.ContainsKey(name), name));
        Assert.All(pictures.Keys, name => Assert.True(game.Lists[game.Showroom.ListSlug].Contains(name), name));
    }

    private async Task<ItemShowroomContent?> BuildAsync(string gameSlug, params ItemPriceListRowReadModel[] rows)
    {
        using var scope = factory.Services.CreateScope();
        var services = scope.ServiceProvider;
        var options = services.GetRequiredService<IOptions<ItemPriceListOptions>>();
        var builder = new ItemPriceListShowroomBuilder(
            new ItemPriceListReader(new FakeQuery(new ItemPriceListReadModel(22, "RuneScape 3", LastDate, rows)), options),
            services.GetRequiredService<IItemPictureColour>(),
            services.GetRequiredService<IStringLocalizer<ItemPriceListModel>>(),
            options);
        return await builder.BuildAsync(gameSlug, new StageContent(string.Empty, Kind: "Rare item prices"), CancellationToken.None);
    }

    private static ItemPriceListRowReadModel Row(string name, decimal price)
    {
        var slug = name.ToLowerInvariant().Replace(' ', '-');
        return new(name, "/items/" + slug + "/", price, null, price, null, null, [new(LastDate.AddDays(-1), price), new(LastDate, price)])
        {
            ImageSourceUrl = "/images/drawn/party-hat-" + slug.Split('-')[0] + ".webp",
        };
    }

    private sealed class FakeQuery(ItemPriceListReadModel answer) : IItemPriceListQuery
    {
        public Task<ItemPriceListReadModel?> GetAsync(ItemPriceListRequest request, CancellationToken cancellationToken) => Task.FromResult<ItemPriceListReadModel?>(answer);
    }
}
