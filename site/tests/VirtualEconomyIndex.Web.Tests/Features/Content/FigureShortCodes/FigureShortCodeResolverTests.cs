using VirtualEconomyIndex.Web.Features.Content.FigureShortCodes;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.FigureShortCodes;

public sealed class FigureShortCodeResolverTests
{
    private readonly FigureShortCodeResolver resolver = new();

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
