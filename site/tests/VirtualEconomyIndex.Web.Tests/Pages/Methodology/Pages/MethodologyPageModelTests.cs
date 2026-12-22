using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Layout;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Features.Content.FrontMatter;
using VirtualEconomyIndex.Web.Pages.Methodology.Pages;
using VirtualEconomyIndex.Web.Pages.Support;
using static VirtualEconomyIndex.Web.Tests.Pages.Methodology.Pages.MethodologyTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Pages.Methodology.Pages;

public sealed class MethodologyPageModelTests
{
    private const string ReferencePricePath = "/methodology/reference-price/";

    [Fact]
    public async Task An_unknown_metric_is_not_found()
    {
        var model = CreateModel(new FakeDocumentService(), out _);

        var result = await model.OnGetAsync("no-such-metric", CancellationToken.None);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task The_heading_and_title_follow_the_methodology_pattern()
    {
        var model = CreateModel(new FakeDocumentService(Document(ReferencePricePath, "Reference price: methodology")), out _);

        var result = await model.OnGetAsync("reference-price", CancellationToken.None);

        Assert.IsType<PageResult>(result);
        Assert.Equal("How reference price is calculated", model.Heading);
        Assert.Equal("Reference price", model.MetricName);
        Assert.Equal("How Reference price Is Calculated - Methodology", model.Metadata.Title);
        Assert.Equal(ReferencePricePath, model.Metadata.CanonicalPath);
        Assert.Equal(IndexState.Indexable, model.Metadata.IndexState);
        Assert.Equal("website", model.Metadata.OpenGraph.Type);
        Assert.Equal(["content"], model.Metadata.CacheTags);
        Assert.InRange(model.Metadata.Description.Length, 120, 155);
    }

    [Fact]
    public async Task The_page_about_the_sources_has_its_own_title_as_heading()
    {
        var model = CreateModel(new FakeDocumentService(Document("/methodology/data-sources/", "Data Sources and Attribution")), out _);

        await model.OnGetAsync("data-sources", CancellationToken.None);

        Assert.Equal("Data Sources and Attribution", model.Heading);
    }

    [Fact]
    public async Task A_name_that_starts_with_an_acronym_keeps_its_capitals_in_the_heading()
    {
        var model = CreateModel(new FakeDocumentService(Document("/methodology/cs2-100/", "VEI CS2 100: methodology")), out _);

        await model.OnGetAsync("cs2-100", CancellationToken.None);

        Assert.Equal("How VEI CS2 100 is calculated", model.Heading);
    }

    [Fact]
    public async Task A_title_without_the_suffix_is_the_metric_name()
    {
        var model = CreateModel(new FakeDocumentService(Document("/methodology/data-sources/", "Data Sources and Attribution")), out _);

        await model.OnGetAsync("data-sources", CancellationToken.None);

        Assert.Equal("Data Sources and Attribution", model.MetricName);
    }

    [Fact]
    public async Task The_page_type_is_methodology()
    {
        var model = CreateModel(new FakeDocumentService(Document(ReferencePricePath, "Reference price: methodology")), out _);

        await model.OnGetAsync("reference-price", CancellationToken.None);

        Assert.Equal(WebPageTypes.Methodology, model.ViewData[LayoutViewDataKeys.PageType]);
    }

    [Fact]
    public async Task The_breadcrumb_is_home_methodology_and_the_metric()
    {
        var model = CreateModel(new FakeDocumentService(Document(ReferencePricePath, "Reference price: methodology")), out _);

        await model.OnGetAsync("reference-price", CancellationToken.None);

        Assert.Equal(
            [("Home", "/"), ("Methodology", "/methodology/"), ("Reference price", null)],
            model.Metadata.Breadcrumb.Select(entry => (entry.Text, entry.Path)));
    }

    [Fact]
    public async Task The_last_updated_date_is_the_modified_date_of_the_file()
    {
        var model = CreateModel(new FakeDocumentService(Document(ReferencePricePath, "Reference price: methodology", updated: new DateOnly(2027, 1, 5))), out _);

        await model.OnGetAsync("reference-price", CancellationToken.None);

        Assert.Equal(new DateOnly(2027, 1, 5), model.LastUpdated);
    }

    [Fact]
    public async Task The_change_log_is_the_front_matter_list_and_is_empty_without_one()
    {
        var entries = new[] { new ContentChangelogEntry(new DateOnly(2026, 12, 19), "Raised the outlier factor.") };
        var withLog = CreateModel(new FakeDocumentService(Document(ReferencePricePath, "Reference price: methodology", changelog: entries)), out _);
        var withoutLog = CreateModel(new FakeDocumentService(Document(ReferencePricePath, "Reference price: methodology")), out _);

        await withLog.OnGetAsync("reference-price", CancellationToken.None);
        await withoutLog.OnGetAsync("reference-price", CancellationToken.None);

        Assert.Equal(entries, withLog.Changelog);
        Assert.Empty(withoutLog.Changelog);
    }

    [Fact]
    public async Task Related_terms_and_published_tools_become_links()
    {
        var document = Document(
            ReferencePricePath,
            "Reference price: methodology",
            relatedTerms: ["lowest-ask"],
            relatedTools: ["steam-market-fee-calculator", "float-ranges"]);
        var model = CreateModel(new FakeDocumentService(document), out _, null, "/cs2/tools/float-ranges/");

        await model.OnGetAsync("reference-price", CancellationToken.None);

        Assert.Equal(
            [("lowest ask", "/glossary/lowest-ask/"), ("steam market fee calculator", "/cs2/tools/steam-market-fee-calculator/")],
            model.RelatedLinks.Select(link => (link.Text, link.Path)));
    }

    [Fact]
    public async Task A_file_for_all_games_links_no_tools()
    {
        var document = Document(ReferencePricePath, "Reference price: methodology", relatedTools: ["steam-market-fee-calculator"], game: ContentGame.All);
        var model = CreateModel(new FakeDocumentService(document), out _);

        await model.OnGetAsync("reference-price", CancellationToken.None);

        Assert.Empty(model.RelatedLinks);
    }

    [Fact]
    public async Task With_the_article_builder_registered_the_article_node_is_added_from_the_dates_and_no_image()
    {
        var articleBuilder = new FakeArticleNodeBuilder();
        var model = CreateModel(
            new FakeDocumentService(Document(ReferencePricePath, "Reference price: methodology", published: new DateOnly(2026, 12, 18), updated: new DateOnly(2026, 12, 19))),
            out _,
            articleBuilder);

        await model.OnGetAsync("reference-price", CancellationToken.None);

        var node = Assert.Single(model.Metadata.StructuredData);
        Assert.Equal("Article", node["@type"]!.GetValue<string>());
        var facts = articleBuilder.Facts!;
        Assert.Equal("How reference price is calculated", facts.Headline);
        Assert.Equal(ReferencePricePath, facts.Path);
        Assert.Empty(facts.ImagePaths);
        Assert.Equal(new DateTime(2026, 12, 18, 0, 0, 0, DateTimeKind.Utc), facts.PublishedAtUtc);
        Assert.Equal(new DateTime(2026, 12, 19, 0, 0, 0, DateTimeKind.Utc), facts.ModifiedAtUtc);
    }

    [Fact]
    public async Task Without_the_article_builder_the_web_page_node_is_added()
    {
        var model = CreateModel(new FakeDocumentService(Document(ReferencePricePath, "Reference price: methodology")), out _);

        await model.OnGetAsync("reference-price", CancellationToken.None);

        var node = Assert.Single(model.Metadata.StructuredData);
        Assert.Equal("WebPage", node["@type"]!.GetValue<string>());
    }

    [Fact]
    public async Task A_draft_shown_by_configuration_is_noindex()
    {
        var model = CreateModel(new FakeDocumentService(Document(ReferencePricePath, "Reference price: methodology", status: ContentStatus.Draft)), out _);

        await model.OnGetAsync("reference-price", CancellationToken.None);

        Assert.Equal(IndexState.NoIndex, model.Metadata.IndexState);
    }

    private static MethodologyPageModel CreateModel(FakeDocumentService service, out FakeWebPageNodeBuilder webPageBuilder, FakeArticleNodeBuilder? articleBuilder = null, params string[] unpublishedPaths)
    {
        webPageBuilder = new FakeWebPageNodeBuilder();
        var model = new MethodologyPageModel(
            service,
            PatternBuilder,
            webPageBuilder,
            Localizer<MethodologyPageModel>(),
            Options.Create(new ContentOptions { UnpublishedPaths = [.. unpublishedPaths] }),
            articleBuilder);
        model.PageContext = new Microsoft.AspNetCore.Mvc.RazorPages.PageContext
        {
            ViewData = new Microsoft.AspNetCore.Mvc.ViewFeatures.ViewDataDictionary(
                new Microsoft.AspNetCore.Mvc.ModelBinding.EmptyModelMetadataProvider(),
                new Microsoft.AspNetCore.Mvc.ModelBinding.ModelStateDictionary()),
        };
        return model;
    }
}
