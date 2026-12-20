using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Layout;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Features.Content.FrontMatter;
using VirtualEconomyIndex.Web.Pages.Legal.Document;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.Metadata;

namespace VirtualEconomyIndex.Web.Tests.Pages.Legal.Document;

public sealed class LegalDocumentModelTests
{
    [Theory]
    [InlineData("privacy")]
    [InlineData("terms")]
    [InlineData("cookies")]
    [InlineData("affiliate-disclosure")]
    [InlineData("accessibility")]
    public async Task Each_of_the_five_documents_is_loaded_from_its_own_path(string documentSlug)
    {
        var urlPath = "/legal/" + documentSlug + "/";
        var service = new FakeLegalContentDocumentService();
        service.Add(LegalTestDocuments.Create(urlPath));
        var model = CreateModel(service);

        var result = await model.OnGetAsync(documentSlug, CancellationToken.None);

        Assert.IsType<PageResult>(result);
        Assert.Equal(urlPath, model.Metadata.CanonicalPath);
    }

    [Theory]
    [InlineData("unknown")]
    [InlineData("privacy-policy")]
    [InlineData("Privacy")]
    public async Task A_slug_outside_the_five_is_not_found_before_any_query(string documentSlug)
    {
        var service = new FakeLegalContentDocumentService();
        var model = CreateModel(service);

        var result = await model.OnGetAsync(documentSlug, CancellationToken.None);

        Assert.IsType<NotFoundResult>(result);
        Assert.Equal(0, service.CallCount);
    }

    [Fact]
    public async Task A_missing_or_draft_document_is_not_found_and_sets_no_page_type()
    {
        var model = CreateModel(new FakeLegalContentDocumentService());

        var result = await model.OnGetAsync("privacy", CancellationToken.None);

        Assert.IsType<NotFoundResult>(result);
        Assert.False(model.ViewData.ContainsKey(LayoutViewDataKeys.PageType));
    }

    [Fact]
    public async Task A_published_document_fills_the_page()
    {
        var service = new FakeLegalContentDocumentService();
        service.Add(LegalTestDocuments.Create(LegalTestDocuments.PrivacyUrlPath));
        var model = CreateModel(service);

        var result = await model.OnGetAsync("privacy", CancellationToken.None);

        Assert.IsType<PageResult>(result);
        Assert.Equal("Privacy Policy | Virtual Economy Index", model.Metadata.Title);
        Assert.Equal("What personal data the site stores.", model.Metadata.Description);
        Assert.Equal(IndexState.Indexable, model.Metadata.IndexState);
        Assert.Equal(new DateTime(2026, 12, 19, 0, 0, 0, DateTimeKind.Utc), model.Metadata.ContentModifiedAtUtc);
        Assert.Equal("Privacy Policy", model.Document.FrontMatter.Title);
        Assert.Equal(WebPageTypes.Legal, model.ViewData[LayoutViewDataKeys.PageType]);
        Assert.Equal(true, model.ViewData[LayoutViewDataKeys.HideAdvertising]);
        Assert.Contains("content", model.Metadata.CacheTags);
    }

    [Fact]
    public async Task The_breadcrumb_is_home_then_the_title_and_the_structured_data_has_one_web_page_node()
    {
        var service = new FakeLegalContentDocumentService();
        service.Add(LegalTestDocuments.Create(LegalTestDocuments.PrivacyUrlPath));
        var model = CreateModel(service);

        await model.OnGetAsync("privacy", CancellationToken.None);

        Assert.Equal(
            [new BreadcrumbEntry("BreadcrumbHome", "/"), new BreadcrumbEntry("Privacy Policy", null)],
            model.Metadata.Breadcrumb);
        Assert.Equal(2, model.Trail.Count);
        Assert.Null(model.Trail[1].Url);
        var node = Assert.Single(model.Metadata.StructuredData);
        Assert.Equal("WebPage", node["@type"]?.GetValue<string>());
    }

    [Fact]
    public async Task A_draft_shown_by_configuration_is_no_index()
    {
        var service = new FakeLegalContentDocumentService();
        service.Add(LegalTestDocuments.Create(LegalTestDocuments.PrivacyUrlPath, ContentStatus.Draft));
        var model = CreateModel(service);

        var result = await model.OnGetAsync("privacy", CancellationToken.None);

        Assert.IsType<PageResult>(result);
        Assert.Equal(IndexState.NoIndex, model.Metadata.IndexState);
    }

    private static LegalDocumentModel CreateModel(IContentDocumentService service) =>
        LegalTestDocuments.WithViewData(new LegalDocumentModel(
            service,
            new FakeLegalPatternBuilder(),
            new FakeWebPageNodeBuilder(),
            new KeyStringLocalizer<LegalDocumentModel>()));
}
