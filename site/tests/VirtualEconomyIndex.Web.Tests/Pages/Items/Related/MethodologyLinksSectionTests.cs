using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Features.Content.FrontMatter;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;
using VirtualEconomyIndex.Web.Pages.Items.Related;
using static VirtualEconomyIndex.Web.Tests.Pages.Items.Variant.VariantTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Pages.Items.Related;

public sealed class MethodologyLinksSectionTests
{
    [Fact]
    public async Task Links_the_configured_pages_that_are_published_in_the_configured_order()
    {
        var model = await BuildAsync("/methodology/other/", "/methodology/spread/", "/methodology/reference-price/");

        Assert.NotNull(model);
        Assert.Equal("How we calculate this", model.Heading);
        Assert.Equal(["/methodology/reference-price/", "/methodology/spread/"], model.Links.Select(link => link.Path));
        Assert.Equal("Title of /methodology/spread/", model.Links[1].Title);
    }

    [Fact]
    public async Task Without_a_published_page_there_is_no_section() => Assert.Null(await BuildAsync("/methodology/other/"));

    [Fact]
    public async Task A_game_with_its_own_published_article_links_only_that()
    {
        var options = new ItemsRelatedOptions { MethodologyPaths = ["/methodology/spread/"], MethodologyArticles = { ["cs2"] = "/learn/how-we-measure/" } };

        Assert.Equal(["/learn/how-we-measure/"], (await BuildAsync(options, "/methodology/spread/", "/learn/how-we-measure/"))!.Links.Select(link => link.Path));
        Assert.Equal(["/methodology/spread/"], (await BuildAsync(options, "/methodology/spread/"))!.Links.Select(link => link.Path));
    }

    private static Task<MethodologyLinksModel?> BuildAsync(params string[] publishedPaths) =>
        BuildAsync(new ItemsRelatedOptions { MethodologyPaths = ["/methodology/reference-price/", "/methodology/spread/", "/methodology/draft/"] }, publishedPaths);

    private static async Task<MethodologyLinksModel?> BuildAsync(ItemsRelatedOptions options, params string[] publishedPaths)
    {
        var section = new MethodologyLinksSection(
            new FakeContentDocuments(publishedPaths),
            Options.Create(options),
            Localizer<MethodologyLinksSection>());
        return (MethodologyLinksModel?)await section.BuildModelAsync(Context(StandardItem(), 2), CancellationToken.None);
    }

    private sealed class FakeContentDocuments(string[] publishedPaths) : IContentDocumentService
    {
        public Task<ContentDocument?> GetByUrlPathAsync(string urlPath, CancellationToken cancellationToken) =>
            Task.FromResult(publishedPaths.Contains(urlPath)
                ? new ContentDocument(new ContentFrontMatter { Title = "Title of " + urlPath }, new ContentBody([], [], 0, []), urlPath, DateTime.UnixEpoch)
                : null);

        public Task<IReadOnlyList<ContentSummary>> ListAsync(ContentType contentType, int pageNumber, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<ContentSummary>>(
                [.. publishedPaths.Select(path => new ContentSummary("Title of " + path, "Description", path, null, null, null, new DateOnly(2026, 12, 18)))]);
    }
}
