using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.AspNetCore.Routing;
using VirtualEconomyIndex.Web.Components.Layout;
using VirtualEconomyIndex.Web.Components.TagHelpers;

namespace VirtualEconomyIndex.Web.Tests.Layout;

/// <summary><c>&lt;require-script /&gt;</c> prints nothing; <c>&lt;page-scripts /&gt;</c> prints each required script once.</summary>
public sealed class ScriptTagHelperTests
{
    [Fact]
    public void Require_script_prints_nothing_and_requires_the_script()
    {
        using var environment = new TestWebHostEnvironment("menu");
        var registry = new PageScriptRegistry(environment);

        var output = Process(new RequireScriptTagHelper(registry) { Name = "menu" }, "require-script");

        Assert.Null(output.TagName);
        Assert.Equal(string.Empty, output.Content.GetContent());
        Assert.Equal(["menu"], registry.RequiredScriptNames);
    }

    [Fact]
    public void A_view_that_requires_one_script_twice_gets_one_script_element()
    {
        using var environment = new TestWebHostEnvironment("x");
        var registry = new PageScriptRegistry(environment);

        Process(new RequireScriptTagHelper(registry) { Name = "x" }, "require-script");
        Process(new RequireScriptTagHelper(registry) { Name = "x" }, "require-script");
        var html = Process(PageScripts(registry), "page-scripts").Content.GetContent();

        Assert.Equal("<script type=\"module\" src=\"/scripts/x.js?v=version-of-/scripts/x.js\"></script>\n", html);
    }

    [Fact]
    public void Page_scripts_prints_modules_in_first_required_order()
    {
        using var environment = new TestWebHostEnvironment("menu", "toast");
        var registry = new PageScriptRegistry(environment);
        registry.Require("toast");
        registry.Require("menu");

        var output = Process(PageScripts(registry), "page-scripts");

        Assert.Null(output.TagName);
        Assert.Equal(
            "<script type=\"module\" src=\"/scripts/toast.js?v=version-of-/scripts/toast.js\"></script>\n"
            + "<script type=\"module\" src=\"/scripts/menu.js?v=version-of-/scripts/menu.js\"></script>\n",
            output.Content.GetContent());
    }

    [Fact]
    public void Page_scripts_prints_nothing_when_no_script_is_required()
    {
        using var environment = new TestWebHostEnvironment();

        var output = Process(PageScripts(new PageScriptRegistry(environment)), "page-scripts");

        Assert.Null(output.TagName);
        Assert.Equal(string.Empty, output.Content.GetContent());
    }

    [Fact]
    public void Require_script_throws_for_an_unknown_name()
    {
        using var environment = new TestWebHostEnvironment("menu");
        var registry = new PageScriptRegistry(environment);

        Assert.Throws<InvalidOperationException>(() => Process(new RequireScriptTagHelper(registry) { Name = "x" }, "require-script"));
    }

    private static PageScriptsTagHelper PageScripts(IPageScriptRegistry registry) =>
        new(registry, new FakeFileVersionProvider())
        {
            ViewContext = new ViewContext
            {
                HttpContext = new DefaultHttpContext(),
                RouteData = new RouteData(),
                ActionDescriptor = new ActionDescriptor(),
                ViewData = new ViewDataDictionary(new EmptyModelMetadataProvider(), new ModelStateDictionary()),
            },
        };

    private static TagHelperOutput Process(TagHelper tagHelper, string tagName)
    {
        var context = new TagHelperContext(tagName, new TagHelperAttributeList(), new Dictionary<object, object>(), Guid.NewGuid().ToString("N"));
        var output = new TagHelperOutput(tagName, new TagHelperAttributeList(), (_, _) => Task.FromResult<TagHelperContent>(new DefaultTagHelperContent()));
        tagHelper.Process(context, output);
        return output;
    }

    private sealed class FakeFileVersionProvider : IFileVersionProvider
    {
        public string AddFileVersionToPath(PathString requestPathBase, string path) => $"{path}?v=version-of-{path}";
    }
}
