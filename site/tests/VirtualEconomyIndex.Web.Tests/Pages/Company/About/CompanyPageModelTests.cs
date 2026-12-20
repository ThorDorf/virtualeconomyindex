using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Breadcrumb;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Features.Content.FrontMatter;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;
using VirtualEconomyIndex.Web.Pages.Company.About;
using VirtualEconomyIndex.Web.Components.Layout;
using VirtualEconomyIndex.Web.Pages.Support;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace VirtualEconomyIndex.Web.Tests.Pages.Company.About;

public sealed class CompanyPageModelTests
{
    [Fact]
    public async Task A_missing_about_file_is_not_found()
    {
        var model = CreateAboutModel(new FakeCompanyContentDocumentService(), out _);

        var result = await model.OnGetAsync(CancellationToken.None);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task A_not_found_answer_carries_the_content_tag_so_the_content_import_evicts_it()
    {
        var model = CreateAboutModel(new FakeCompanyContentDocumentService(), out _);

        await model.OnGetAsync(CancellationToken.None);

        Assert.Equal(["content"], model.Metadata.CacheTags);
    }

    [Fact]
    public async Task A_published_about_file_fills_the_page()
    {
        var model = CreateAboutModel(new FakeCompanyContentDocumentService(Document(CompanyPageModel.AboutPath, ContentStatus.Published)), out var nodes);

        var result = await model.OnGetAsync(CancellationToken.None);

        Assert.IsType<PageResult>(result);
        Assert.Equal("About Virtual Economy Index | Virtual Economy Index", model.Metadata.Title);
        Assert.Equal(CompanyPageModel.AboutPath, model.Metadata.CanonicalPath);
        Assert.Equal(IndexState.Indexable, model.Metadata.IndexState);
        Assert.Equal(["content"], model.Metadata.CacheTags);
        Assert.Equal(WebPageTypes.Company, model.ViewData[LayoutViewDataKeys.PageType]);
        Assert.Equal(true, model.ViewData[LayoutViewDataKeys.HideAdvertising]);
        Assert.Equal(
            [new BreadcrumbItem("Home", "/"), new BreadcrumbItem("About Virtual Economy Index", null)],
            model.Trail);
        Assert.Equal(["Home", "About Virtual Economy Index"], model.Metadata.Breadcrumb.Select(entry => entry.Text));
        Assert.Null(model.Metadata.Breadcrumb[1].Path);
        Assert.Equal(0, model.BodyModel.InContentSlotCount);
        Assert.Single(model.Metadata.StructuredData);
        Assert.Equal("WebPage", model.Metadata.StructuredData[0]["@type"]!.GetValue<string>());
        Assert.Same(model.Metadata, nodes.LastMetadata);
    }

    [Fact]
    public async Task A_published_contact_file_fills_the_page_at_its_own_path()
    {
        var model = CreateContactModel(new FakeCompanyContentDocumentService(Document(CompanyPageModel.ContactPath, ContentStatus.Published)), out _);

        var result = await model.OnGetAsync(CancellationToken.None);

        Assert.IsType<PageResult>(result);
        Assert.Equal(CompanyPageModel.ContactPath, model.Metadata.CanonicalPath);
        Assert.Equal("Contact | Virtual Economy Index", model.Metadata.Title);
    }

    [Fact]
    public async Task A_contact_request_does_not_serve_the_about_file()
    {
        var model = CreateContactModel(new FakeCompanyContentDocumentService(Document(CompanyPageModel.AboutPath, ContentStatus.Published)), out _);

        var result = await model.OnGetAsync(CancellationToken.None);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task A_draft_shown_by_configuration_is_noindex()
    {
        var model = CreateAboutModel(new FakeCompanyContentDocumentService(Document(CompanyPageModel.AboutPath, ContentStatus.Draft)), out _);

        var result = await model.OnGetAsync(CancellationToken.None);

        Assert.IsType<PageResult>(result);
        Assert.Equal(IndexState.NoIndex, model.Metadata.IndexState);
    }

    [Fact]
    public void The_company_paths_are_about_and_contact()
    {
        Assert.Equal(["/about/", "/contact/"], CompanyPageModel.Paths);
    }

    private static AboutModel CreateAboutModel(IContentDocumentService service, out FakeCompanyWebPageNodeBuilder nodes)
    {
        nodes = new FakeCompanyWebPageNodeBuilder();
        return new AboutModel(service, new FakeCompanyPatternBuilder(), nodes, new FakeCompanyLocalizer()) { PageContext = CreatePageContext() };
    }

    private static ContactModel CreateContactModel(IContentDocumentService service, out FakeCompanyWebPageNodeBuilder nodes)
    {
        nodes = new FakeCompanyWebPageNodeBuilder();
        return new ContactModel(service, new FakeCompanyPatternBuilder(), nodes, new FakeCompanyLocalizer()) { PageContext = CreatePageContext() };
    }

    private static PageContext CreatePageContext() => new()
    {
        ViewData = new ViewDataDictionary(new EmptyModelMetadataProvider(), new ModelStateDictionary()),
    };

    private static ContentDocument Document(string urlPath, ContentStatus status)
    {
        var title = urlPath == CompanyPageModel.AboutPath ? "About Virtual Economy Index" : "Contact";
        var frontMatter = new ContentFrontMatter
        {
            Title = title,
            Description = "A description of the company page.",
            Type = ContentFileType.Page,
            Status = status,
            Author = "editorial-team",
            Published = new DateOnly(2026, 12, 18),
        };
        var body = new ContentBody([new HtmlContentSegment(new HtmlString("<p>Text.</p>"), true)], [], 1, []);
        return new ContentDocument(frontMatter, body, urlPath, new DateTime(2026, 12, 18, 0, 0, 0, DateTimeKind.Utc));
    }
}
