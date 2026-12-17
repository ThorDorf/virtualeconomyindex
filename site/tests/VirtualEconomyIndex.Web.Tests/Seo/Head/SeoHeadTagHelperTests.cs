using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Head;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Seo.Head;

public sealed class SeoHeadTagHelperTests
{
    private sealed class SamplePageModel : PublicPageModel
    {
    }

    private sealed class RecordingContributor(int order, string text, List<string> calls) : ISeoHeadContributor
    {
        public int Order => order;

        public void Contribute(PageMetadata metadata, HttpContext httpContext, IHtmlContentBuilder output)
        {
            calls.Add(text);
            output.AppendHtml(text);
        }
    }

    private static readonly IOptions<SeoOptions> Options =
        Microsoft.Extensions.Options.Options.Create(new SeoOptions { PublicOrigin = "https://virtualeconomyindex.com" });

    private static CoreHeadContributor CoreContributor() =>
        new(new AbsoluteUrlBuilder(Options), new RobotsDirectiveResolver(), Options);

    private static string Render(IEnumerable<ISeoHeadContributor> contributors, object? model, Action<ViewDataDictionary>? configureViewData = null)
    {
        var viewData = new ViewDataDictionary(new EmptyModelMetadataProvider(), new ModelStateDictionary()) { Model = model };
        configureViewData?.Invoke(viewData);
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Path = "/Error/";
        var viewContext = new ViewContext
        {
            HttpContext = httpContext,
            ViewData = viewData,
        };

        var tagHelper = new SeoHeadTagHelper(contributors, Options) { ViewContext = viewContext };
        var context = new TagHelperContext("seo-head", [], new Dictionary<object, object>(), "id");
        var output = new TagHelperOutput(
            "seo-head",
            [],
            (_, _) => Task.FromResult<TagHelperContent>(new DefaultTagHelperContent()));
        tagHelper.Process(context, output);

        Assert.Null(output.TagName);
        using var writer = new StringWriter();
        output.Content.WriteTo(writer, System.Text.Encodings.Web.HtmlEncoder.Default);
        return writer.ToString();
    }

    private static int Count(string html, string fragment) =>
        html.Split(fragment, StringSplitOptions.None).Length - 1;

    [Fact]
    public void A_public_page_renders_one_title_one_canonical_and_one_robots_meta()
    {
        var model = new SamplePageModel();
        model.Metadata.Title = "Rifles";
        model.Metadata.CanonicalPath = "/cs2/rifles/";
        model.Metadata.IndexState = IndexState.Indexable;

        var html = Render([CoreContributor()], model);

        Assert.Equal(1, Count(html, "<title>"));
        Assert.Equal(1, Count(html, "rel=\"canonical\""));
        Assert.Equal(1, Count(html, "name=\"robots\""));
        Assert.Contains("content=\"index, follow, max-image-preview:large\"", html);
    }

    [Fact]
    public void A_page_that_is_not_a_public_page_and_sets_no_view_data_is_noindex_nofollow_with_the_site_name()
    {
        var html = Render([CoreContributor()], model: null);

        Assert.Contains("<meta name=\"robots\" content=\"noindex, nofollow\">", html);
        Assert.Contains("<title>Virtual Economy Index</title>", html);
        Assert.Contains("href=\"https://virtualeconomyindex.com/error/\"", html);
    }

    [Fact]
    public void A_page_that_is_not_a_public_page_takes_title_and_robots_directive_from_view_data()
    {
        var html = Render(
            [CoreContributor()],
            model: null,
            viewData =>
            {
                viewData["Title"] = "Style guide";
                viewData["RobotsDirective"] = "noindex, follow";
            });

        Assert.Contains("<title>Style guide</title>", html);
        Assert.Contains("content=\"noindex, follow\"", html);
    }

    [Fact]
    public void Contributors_are_called_in_ascending_order()
    {
        var calls = new List<string>();
        var html = Render(
            [new RecordingContributor(300, "c", calls), new RecordingContributor(100, "a", calls), new RecordingContributor(200, "b", calls)],
            new SamplePageModel());

        Assert.Equal(["a", "b", "c"], calls);
        Assert.Equal("abc", html);
    }

    [Fact]
    public void The_host_registers_the_core_contributor_and_the_resolver_and_the_tag_helper_is_a_tag_helper()
    {
        using var factory = new HostingWebApplicationFactory();
        _ = factory.Server;

        Assert.Contains(factory.Services.GetServices<ISeoHeadContributor>(), contributor => contributor is CoreHeadContributor);
        Assert.NotNull(factory.Services.GetService<RobotsDirectiveResolver>());
        Assert.True(typeof(ITagHelper).IsAssignableFrom(typeof(SeoHeadTagHelper)));
    }
}
