using VirtualEconomyIndex.Data.Queries.Indexes;
using VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;
using static VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes.InlineShortCodeTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes;

public sealed class IndexBaseDateShortCodeResolverTests
{
    private static IndexBaseDateShortCodeResolver Create(IndexPageReadModel? page) => new(new FakeIndexPageQuery(page), Values);

    [Fact]
    public async Task The_base_date_is_formatted_as_a_date()
    {
        Assert.Equal("1 Jan 2025", Render(await Create(IndexPage()).ResolveAsync(Invocation("index-base-date", "cs2-100"), GameContext, default)));
    }

    [Fact]
    public async Task An_unknown_slug_and_bad_arguments_give_the_missing_value()
    {
        Assert.Null(await Create(IndexPage()).ResolveAsync(Invocation("index-base-date", "unknown"), GameContext, default));
        Assert.Null(await Create(IndexPage()).ResolveAsync(Invocation("index-base-date"), GameContext, default));
    }
}
