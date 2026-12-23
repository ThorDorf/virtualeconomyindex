using VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;
using VirtualEconomyIndex.Worker.Jobs.ContainerValuationJob;
using static VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes.InlineShortCodeTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes;

public sealed class KeyPriceShortCodeResolverTests
{
    private static KeyPriceShortCodeResolver Create() =>
        new(Values, Formatter, Microsoft.Extensions.Options.Options.Create(new ContainerValuationJobOptions { KeyPrice = 2.75m }));

    [Fact]
    public async Task The_key_price_is_the_one_the_case_valuation_counts_with() =>
        Assert.Equal("$2.75", Render(await Create().ResolveAsync(Invocation("key-price"), GameContext, default)));

    [Fact]
    public async Task Arguments_give_the_missing_value() =>
        Assert.Null(await Create().ResolveAsync(Invocation("key-price", "x"), GameContext, default));
}
