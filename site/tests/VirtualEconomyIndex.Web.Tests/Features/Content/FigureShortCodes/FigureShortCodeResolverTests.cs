using VirtualEconomyIndex.Domain.Calculators.SteamMarketFee;
using VirtualEconomyIndex.Web.Features.Content.FigureShortCodes;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;
using VirtualEconomyIndex.Web.Pages.EditorialBlocks.Figures;
using static VirtualEconomyIndex.Web.Tests.Features.Content.TableShortCodes.TableShortCodeTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.FigureShortCodes;

public sealed class FigureShortCodeResolverTests
{
    private readonly FigureShortCodeResolver resolver = new(new FakeMarketplaces(Marketplace("Alpha", new DateOnly(2026, 12, 1)), Marketplace("Beta")));

    public static TheoryData<string> Names => [.. FigureShortCodeResolver.PartialPaths.Keys];

    [Theory]
    [MemberData(nameof(Names))]
    public async Task Every_figure_is_a_partial_view_of_the_site(string name)
    {
        var result = Assert.IsType<BlockShortCodeResult>(await ResolveAsync(name));

        Assert.Equal(FigureShortCodeResolver.PartialPaths[name], result.PartialPath);
        Assert.Contains("/Pages/EditorialBlocks/Figures/" + Path.GetFileName(result.PartialPath), CompiledViewPaths());
    }

    [Theory]
    [InlineData("no-such-figure")]
    [InlineData("spread", "extra")]
    [InlineData]
    public async Task An_unknown_figure_has_no_value(params string[] arguments) => Assert.Null(await ResolveAsync(arguments));

    [Fact]
    public async Task The_seller_fees_are_those_of_the_marketplaces_whose_fee_is_confirmed()
    {
        var result = Assert.IsType<BlockShortCodeResult>(await ResolveAsync("seller-fees"));

        var fees = Assert.IsType<SellerFees>(result.Model);
        Assert.Equal(new SellerFee("Alpha", 15_00), Assert.Single(fees.Fees));
        Assert.Equal(new DateOnly(2026, 12, 1), fees.CheckedOn);
        Assert.Null(SellerFees.Create([Marketplace("Beta")]));
    }

    [Fact]
    public async Task The_steam_fee_is_calculated_from_the_rates()
    {
        var result = Assert.IsType<BlockShortCodeResult>(await ResolveAsync("steam-fee"));

        Assert.Equal(new SteamMarketFeeBreakdown(870, 43, 87, 1000), result.Model);
    }

    [Fact]
    public void Only_the_figure_code_is_answered()
    {
        Assert.True(resolver.CanResolve(new ShortCodeInvocation("figure", ["spread"], IsBlock: true)));
        Assert.False(resolver.CanResolve(new ShortCodeInvocation("table", ["spread"], IsBlock: true)));
    }

    private static IEnumerable<string> CompiledViewPaths() =>
        typeof(FigureShortCodeResolver).Assembly.GetCustomAttributes(typeof(Microsoft.AspNetCore.Razor.Hosting.RazorCompiledItemAttribute), inherit: false)
            .Cast<Microsoft.AspNetCore.Razor.Hosting.RazorCompiledItemAttribute>()
            .Select(item => item.Identifier);

    private ValueTask<ShortCodeResult?> ResolveAsync(params string[] arguments) =>
        resolver.ResolveAsync(new ShortCodeInvocation("figure", arguments, IsBlock: true), new ShortCodeContext("/learn/float/", "cs2"), CancellationToken.None);
}
