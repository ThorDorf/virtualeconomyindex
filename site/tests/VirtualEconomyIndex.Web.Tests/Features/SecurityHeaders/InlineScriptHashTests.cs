using System.Net;
using System.Security.Cryptography;
using System.Text;
using AngleSharp.Html.Parser;
using VirtualEconomyIndex.Web.Components.HeadScript;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Features.SecurityHeaders;

/// <summary>
/// The shared layout's inline head script is allowed by its SHA-256 hash in <c>Security:ContentSecurityPolicy:ScriptHashes</c>
/// (architecture section 3.8). A change of the script text without a new hash in <c>Web.SecurityHeaders.json</c> fails here.
/// </summary>
public sealed class InlineScriptHashTests
{
    [Fact]
    public async Task Every_inline_script_of_a_layout_page_is_allowed_by_its_hash_in_the_policy()
    {
        using var factory = new HostingWebApplicationFactory(additionalSettings: new Dictionary<string, string?>
        {
            ["StyleGuide:Enabled"] = "true",
        });
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/style-guide/tokens/", UriKind.Relative));
        var body = await response.Content.ReadAsStringAsync();
        var policy = response.Headers.GetValues("Content-Security-Policy").Single();
        var scriptSources = policy.Split("; ")
            .Single(directive => directive.StartsWith("script-src ", StringComparison.Ordinal))
            .Split(' ');
        var inlineScripts = new HtmlParser().ParseDocument(body).QuerySelectorAll("script:not([src]):not([type='application/ld+json'])").ToList();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotEmpty(inlineScripts);
        Assert.All(inlineScripts, script =>
            Assert.Contains("'sha256-" + Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(script.TextContent))) + "'", scriptSources));
    }

    [Fact]
    public async Task The_rendered_head_script_is_the_text_whose_hash_the_configuration_lists()
    {
        using var factory = new HostingWebApplicationFactory(additionalSettings: new Dictionary<string, string?>
        {
            ["StyleGuide:Enabled"] = "true",
        });
        using var client = factory.CreateClient();

        var body = await client.GetStringAsync(new Uri("/style-guide/tokens/", UriKind.Relative));

        Assert.Contains("<script>" + ThemeHeadScript.Content + "</script>", body, StringComparison.Ordinal);
        Assert.Contains(ThemeHeadScript.ContentSecurityPolicyHash, SecurityHeadersFragmentScriptHashes());
    }

    private static List<string> SecurityHeadersFragmentScriptHashes()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Configuration", "Web.SecurityHeaders.json");
        var fragment = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(path))!;
        return fragment["Security"]!["ContentSecurityPolicy"]!["ScriptHashes"]!.AsArray()
            .Select(hash => hash!.GetValue<string>())
            .ToList();
    }
}
