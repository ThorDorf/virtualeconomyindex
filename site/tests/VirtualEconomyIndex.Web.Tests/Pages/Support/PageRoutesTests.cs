using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Tests.Pages.Support;

public sealed class PageRoutesTests
{
    private static DefaultEndpointDataSource Endpoints(params string[] templates) =>
        new(templates.Select(template => new RouteEndpoint(_ => Task.CompletedTask, RoutePatternFactory.Parse(template), 0, EndpointMetadataCollection.Empty, template)));

    [Theory]
    [InlineData("/cs2/", "/cs2/")]
    [InlineData("/cs2/rifles/", null)]
    [InlineData("/cs2/rifles/ak-47/", null)]
    [InlineData("/cs2/items/ak-47-redline/field-tested/", null)]
    [InlineData(null, null)]
    public void With_only_the_game_hub_built_only_the_hub_is_linked(string? path, string? expected) =>
        Assert.Equal(expected, Endpoints("{gameSlug:game}/", "{gameSlug:game}/cases/{containerSlug}/").BreadcrumbPath(path));

    [Fact]
    public void A_list_page_is_linked_once_it_is_built() =>
        Assert.Equal("/cs2/rifles/ak-47/", Endpoints("{gameSlug:game}/{categorySlug}/{subcategorySlug}/").BreadcrumbPath("/cs2/rifles/ak-47/"));

    [Fact]
    public void The_category_list_does_not_count_as_the_case_list()
    {
        Assert.False(Endpoints("{gameSlug:game}/{categorySlug}/").HasPage(PageRoutes.CaseList));
        Assert.True(Endpoints("{gameSlug:game}/cases/").HasPage(PageRoutes.CaseList));
    }
}
