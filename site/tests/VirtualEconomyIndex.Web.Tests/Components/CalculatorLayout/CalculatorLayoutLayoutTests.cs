using System.Net;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using Microsoft.AspNetCore.Mvc.Testing;
using VirtualEconomyIndex.Web.Tests.Layout;
using VirtualEconomyIndex.Web.Tests.StyleGuide;

namespace VirtualEconomyIndex.Web.Tests.Components.CalculatorLayout;

/// <summary>
/// The layout rendered by a real page must have the same element structure and class names as the style guide example
/// (convention C11 of the DES task file). The content of the three sections belongs to the page, so it is left out.
/// </summary>
public sealed class CalculatorLayoutLayoutTests : IClassFixture<CalculatorLayoutLayoutTests.Host>
{
    private static readonly string[] FrameSelectors = ["h1", "p.calculator__purpose", "form.calculator", "button.calculator__copy-link", "details.calculator__formula"];
    private readonly Host host;

    public CalculatorLayoutLayoutTests(Host host)
    {
        this.host = host;
    }

    [Fact]
    public async Task The_page_renders_the_same_structure_as_the_desktop_example()
    {
        var document = await LoadAsync(CalculatorLayoutProbePage.RoutePath);
        using var factory = new StyleGuideApplicationFactory();
        var example = await StyleGuideDocument.LoadAsync(factory, "calculator-layout");
        var stage = example.Case("calculator-layout--desktop").QuerySelector(".style-guide-case__stage")!;

        Assert.Equal(DescribeFrame(stage), DescribeFrame(document.QuerySelector("main")!));
    }

    [Fact]
    public async Task Only_the_title_and_the_purpose_stand_above_the_calculator()
    {
        var document = await LoadAsync(CalculatorLayoutProbePage.RoutePath);

        var main = document.QuerySelector("main")!;

        Assert.Equal(["h1", "p", "form"], main.Children.Take(3).Select(child => child.LocalName).ToArray());
        Assert.Equal("p", main.LastElementChild!.LocalName);
        Assert.Equal("after", main.LastElementChild.Id);
    }

    [Fact]
    public async Task The_form_uses_get_and_has_a_submit_button_so_it_works_without_a_script()
    {
        var document = await LoadAsync(CalculatorLayoutProbePage.RoutePath);

        var form = document.QuerySelector("form.calculator")!;

        Assert.Equal("get", form.GetAttribute("method"));
        Assert.Equal("calculator", form.GetAttribute("data-enhance"));
        Assert.Equal("Calculate", form.QuerySelector("div.calculator__inputs > button[type=submit]")!.TextContent.Trim());
        Assert.Equal("polite", form.QuerySelector("output.calculator__results")!.GetAttribute("aria-live"));
        Assert.Equal("Result", form.QuerySelector("output > h2:first-child")!.TextContent);
    }

    [Fact]
    public async Task The_copy_link_button_is_hidden_until_a_script_shows_it_and_both_scripts_are_required()
    {
        var document = await LoadAsync(CalculatorLayoutProbePage.RoutePath);

        var button = document.QuerySelector("button[data-enhance=copy-link]")!;

        Assert.True(button.HasAttribute("hidden"));
        Assert.True(button.ClassList.Contains("button--tertiary"));
        Assert.Equal("Link copied", button.GetAttribute("data-copied-text"));
        var scripts = document.QuerySelectorAll("script[src]").OfType<IHtmlScriptElement>().Select(script => script.Source!).ToList();
        Assert.Contains(scripts, source => source.Contains("/scripts/calculator.js", StringComparison.Ordinal));
        Assert.Contains(scripts, source => source.Contains("/scripts/copy-link.js", StringComparison.Ordinal));
    }

    [Fact]
    public async Task The_head_and_rail_sections_of_the_page_are_passed_on()
    {
        var withoutRail = await LoadAsync(CalculatorLayoutProbePage.RoutePath);
        var withRail = await LoadAsync(CalculatorLayoutProbePage.RoutePath + "?rail=1");

        Assert.NotNull(withoutRail.Head!.QuerySelector("meta[name=probe]"));
        Assert.Null(withoutRail.QuerySelector("aside.page__rail"));
        Assert.Equal("Rail content", withRail.QuerySelector("aside.page__rail")!.TextContent.Trim());
    }

    [Fact]
    public async Task A_page_without_the_model_fails()
    {
        using var client = CreateClient();

        try
        {
            using var response = await client.GetAsync(CalculatorLayoutProbePage.RoutePath + "?model=0");
            Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        }
        catch (InvalidOperationException exception)
        {
            Assert.Contains("CalculatorLayoutModel", exception.Message, StringComparison.Ordinal);
        }
    }

    private static string DescribeFrame(IElement container) => string.Join(
        " ",
        FrameSelectors.Select(selector => Describe(container.QuerySelector(selector)!)));

    private static string Describe(IElement element)
    {
        var classes = element.ClassName is { Length: > 0 } name ? "." + string.Join('.', name.Split(' ', StringSplitOptions.RemoveEmptyEntries)) : string.Empty;
        IEnumerable<IElement> children = element switch
        {
            _ when element.ClassList.Contains("calculator__inputs") => element.Children.TakeLast(1),
            _ when element.ClassList.Contains("calculator__results") => element.Children.Take(1),
            _ when element.ClassList.Contains("calculator__formula") => element.Children.Take(1),
            _ => element.Children,
        };
        var described = children.Select(Describe).ToList();
        return element.LocalName + classes + (described.Count == 0 ? string.Empty : "(" + string.Join(" ", described) + ")");
    }

    private HttpClient CreateClient() =>
        host.Factory.Factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = false });

    private async Task<IHtmlDocument> LoadAsync(string path)
    {
        using var client = CreateClient();
        var response = await client.GetAsync(path);
        var html = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"GET {path} returned {(int)response.StatusCode}: {html}");
        return await new HtmlParser().ParseDocumentAsync(html);
    }

    public sealed class Host : IDisposable
    {
        public LayoutWebApplicationFactory Factory { get; } = new();

        public void Dispose() => Factory.Dispose();
    }
}
