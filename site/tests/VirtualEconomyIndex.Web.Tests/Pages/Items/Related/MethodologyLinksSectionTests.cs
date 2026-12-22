using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Features.Content.Documents;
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

    private static async Task<MethodologyLinksModel?> BuildAsync(params string[] publishedPaths)
    {
        var section = new MethodologyLinksSection(
            new FakeContentDocuments(publishedPaths),
            Options.Create(new ItemsRelatedOptions { MethodologyPaths = ["/methodology/reference-price/", "/methodology/spread/", "/methodology/draft/"] }),
            Localizer<MethodologyLinksSection>());
        return (MethodologyLinksModel?)await section.BuildModelAsync(Context(StandardItem(), 2), CancellationToken.None);
    }

    private sealed class FakeContentDocuments(string[] publishedPaths) : IContentDocumentService
    {
        public Task<ContentDocument?> GetByUrlPathAsync(string urlPath, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<IReadOnlyList<ContentSummary>> ListAsync(ContentType contentType, int pageNumber, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<ContentSummary>>(
                [.. publishedPaths.Select(path => new ContentSummary("Title of " + path, "Description", path, null, null, null, new DateOnly(2026, 12, 18)))]);
    }
}
