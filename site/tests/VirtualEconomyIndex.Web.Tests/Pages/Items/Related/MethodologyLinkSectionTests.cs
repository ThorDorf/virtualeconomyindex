using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Features.Content.FrontMatter;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;
using VirtualEconomyIndex.Web.Pages.Items.Related;
using static VirtualEconomyIndex.Web.Tests.Pages.Items.Variant.VariantTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Pages.Items.Related;

public sealed class MethodologyLinkSectionTests
{
    [Fact]
    public async Task One_quiet_link_leads_to_the_page_on_the_price()
    {
        var model = await BuildAsync("/methodology/other/", "/methodology/reference-price/");

        Assert.Equal(new MethodologyLinkModel("How we calculate this", "/methodology/reference-price/"), model);
    }

    [Fact]
    public async Task Without_a_published_page_there_is_no_link() => Assert.Null(await BuildAsync("/methodology/other/"));

    [Fact]
    public async Task A_game_with_its_own_page_or_published_article_links_that()
    {
        var options = new ItemsRelatedOptions
        {
            MethodologyPath = "/methodology/reference-price/",
            MethodologyPathsOfGames = { ["cs2"] = "/methodology/spread/" },
            MethodologyArticles = { ["cs2"] = "/learn/how-we-measure/" },
        };

        Assert.Equal("/learn/how-we-measure/", (await BuildAsync(options, "/methodology/spread/", "/learn/how-we-measure/"))!.Path);
        Assert.Equal("/methodology/spread/", (await BuildAsync(options, "/methodology/spread/"))!.Path);
    }

    private static Task<MethodologyLinkModel?> BuildAsync(params string[] publishedPaths) =>
        BuildAsync(new ItemsRelatedOptions { MethodologyPath = "/methodology/reference-price/" }, publishedPaths);

    private static async Task<MethodologyLinkModel?> BuildAsync(ItemsRelatedOptions options, params string[] publishedPaths)
    {
        var section = new MethodologyLinkSection(
            new FakeContentDocuments(publishedPaths),
            Options.Create(options),
            Localizer<MethodologyLinkSection>());
        return (MethodologyLinkModel?)await section.BuildModelAsync(Context(StandardItem(), 2), CancellationToken.None);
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
