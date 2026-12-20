using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Layout;
using VirtualEconomyIndex.Web.Features.Content.FrontMatter;
using VirtualEconomyIndex.Web.Pages.Methodology.Pages;
using VirtualEconomyIndex.Web.Pages.Support;
using static VirtualEconomyIndex.Web.Tests.Pages.Methodology.Pages.MethodologyTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Pages.Methodology.Pages;

public sealed class MethodologyHubModelTests
{
    [Fact]
    public async Task A_missing_hub_document_is_not_found()
    {
        var model = CreateModel(new FakeDocumentService());

        Assert.IsType<NotFoundResult>(await model.OnGetAsync(CancellationToken.None));
    }

    [Fact]
    public async Task The_hub_fills_the_metadata_from_its_file()
    {
        var model = CreateModel(new FakeDocumentService(Document("/methodology/", "Methodology")));

        var result = await model.OnGetAsync(CancellationToken.None);

        Assert.IsType<PageResult>(result);
        Assert.Equal("Methodology - Virtual Economy Index", model.Metadata.Title);
        Assert.Equal("/methodology/", model.Metadata.CanonicalPath);
        Assert.Equal(IndexState.Indexable, model.Metadata.IndexState);
        Assert.Equal(WebPageTypes.EditorialHub, model.ViewData[LayoutViewDataKeys.PageType]);
        Assert.Equal(["content"], model.Metadata.CacheTags);
        Assert.Equal([("Home", "/"), ("Methodology", null)], model.Metadata.Breadcrumb.Select(entry => (entry.Text, entry.Path)));
    }

    [Fact]
    public async Task The_hub_adds_the_web_page_node()
    {
        var model = CreateModel(new FakeDocumentService(Document("/methodology/", "Methodology")));

        await model.OnGetAsync(CancellationToken.None);

        Assert.Equal("WebPage", Assert.Single(model.Metadata.StructuredData)["@type"]!.GetValue<string>());
    }

    [Fact]
    public async Task A_draft_shown_by_configuration_is_noindex()
    {
        var model = CreateModel(new FakeDocumentService(Document("/methodology/", "Methodology", status: ContentStatus.Draft)));

        await model.OnGetAsync(CancellationToken.None);

        Assert.Equal(IndexState.NoIndex, model.Metadata.IndexState);
    }

    private static MethodologyHubModel CreateModel(FakeDocumentService service)
    {
        var model = new MethodologyHubModel(service, PatternBuilder, new FakeWebPageNodeBuilder(), Localizer<MethodologyHubModel>());
        model.PageContext = new Microsoft.AspNetCore.Mvc.RazorPages.PageContext
        {
            ViewData = new Microsoft.AspNetCore.Mvc.ViewFeatures.ViewDataDictionary(
                new Microsoft.AspNetCore.Mvc.ModelBinding.EmptyModelMetadataProvider(),
                new Microsoft.AspNetCore.Mvc.ModelBinding.ModelStateDictionary()),
        };
        return model;
    }
}
