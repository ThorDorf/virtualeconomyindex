using System.Net;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using Microsoft.AspNetCore.Mvc.Testing;
using VirtualEconomyIndex.Web.Components.HeadScript;
using VirtualEconomyIndex.Web.Tests.Layout;

namespace VirtualEconomyIndex.Web.Tests.Components.HeadScript;

/// <summary>The head script as the shared layout prints it.</summary>
public sealed class ThemeHeadScriptLayoutTests : IClassFixture<LayoutRenderingTests.Host>
{
    private readonly LayoutRenderingTests.Host host;

    public ThemeHeadScriptLayoutTests(LayoutRenderingTests.Host host)
    {
        this.host = host;
    }

    [Fact]
    public async Task The_head_script_is_the_first_script_and_the_only_script_without_a_source()
    {
        var document = await LoadAsync(LayoutProbePage.RoutePath + "?scripts=layout-probe");

        var scripts = document.QuerySelectorAll("script").ToList();
        var inline = Assert.Single(scripts, script => !script.HasAttribute("src"));
        Assert.Same(scripts[0], inline);
        Assert.Same(document.Head, inline.ParentElement);
        Assert.Equal(ThemeHeadScript.Content, inline.TextContent);
        Assert.False(inline.HasAttribute("type"));
        Assert.False(inline.HasAttribute("async"));
        Assert.False(inline.HasAttribute("defer"));
    }

    [Fact]
    public async Task The_script_is_the_only_render_blocking_script()
    {
        var document = await LoadAsync(LayoutProbePage.RoutePath + "?scripts=layout-probe");

        var blocking = document.QuerySelectorAll("script").Where(script => script.GetAttribute("type") != "module").ToList();
        Assert.Single(blocking);
    }

    private async Task<IHtmlDocument> LoadAsync(string path)
    {
        using var client = host.Factory.Factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = false });
        var response = await client.GetAsync(path);
        var html = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"GET {path} returned {(int)response.StatusCode}: {html}");
        return await new HtmlParser().ParseDocumentAsync(html);
    }
}
