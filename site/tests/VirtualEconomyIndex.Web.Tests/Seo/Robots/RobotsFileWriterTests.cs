using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Robots;

namespace VirtualEconomyIndex.Web.Tests.Seo.Robots;

public sealed class RobotsFileWriterTests
{
    private const string PublicOrigin = "https://virtualeconomyindex.com";

    private static readonly string[] DefaultDisallowedPaths = ["/account/", "/search/", "/go/", "/owner/", "/api/"];
    private static readonly string[] DefaultAllowedPaths = ["/api/docs/"];
    private static readonly string[] DefaultRetrievalCrawlers =
        ["OAI-SearchBot", "ChatGPT-User", "PerplexityBot", "Perplexity-User", "Claude-SearchBot", "Claude-User"];
    private static readonly string[] DefaultTrainingCrawlers = ["GPTBot", "ClaudeBot", "Google-Extended", "CCBot", "Applebot-Extended"];

    private static readonly string[] ExpectedPathRules =
    [
        "Disallow: /account/",
        "Disallow: /search/",
        "Disallow: /go/",
        "Disallow: /owner/",
        "Disallow: /api/",
        "Allow: /api/docs/",
        "Disallow: /*?",
        "Allow: /*?page=",
        "Disallow: /*?page=*&",
        "Allow: /*?utm_",
    ];

    [Fact]
    public void The_default_output_is_the_playbook_file_with_the_owner_and_api_docs_lines()
    {
        var expectedLines = new List<string>
        {
            "# virtualeconomyindex.com",
            "User-agent: *",
        };
        expectedLines.AddRange(ExpectedPathRules);
        expectedLines.Add(string.Empty);
        expectedLines.Add("# Retrieval crawlers of artificial intelligence assistants (decision SEO-6)");
        expectedLines.AddRange(["User-agent: OAI-SearchBot", "User-agent: ChatGPT-User", "User-agent: PerplexityBot"]);
        expectedLines.AddRange(["User-agent: Perplexity-User", "User-agent: Claude-SearchBot", "User-agent: Claude-User"]);
        expectedLines.AddRange(ExpectedPathRules);
        expectedLines.Add(string.Empty);
        expectedLines.Add("# Training crawlers: allowed on public pages");
        expectedLines.AddRange(["User-agent: GPTBot", "User-agent: ClaudeBot", "User-agent: Google-Extended"]);
        expectedLines.AddRange(["User-agent: CCBot", "User-agent: Applebot-Extended"]);
        expectedLines.AddRange(ExpectedPathRules);
        expectedLines.Add(string.Empty);
        expectedLines.Add("Sitemap: https://virtualeconomyindex.com/sitemap.xml");

        var expected = string.Join('\n', expectedLines) + '\n';

        Assert.Equal(expected, CreateWriter().Write());
    }

    [Fact]
    public void The_force_no_index_switch_writes_a_disallow_all_file()
    {
        var writer = CreateWriter(forceNoIndex: true);

        Assert.Equal("User-agent: *\nDisallow: /\n", writer.Write());
    }

    [Fact]
    public void Static_asset_and_share_paths_are_never_disallowed()
    {
        var text = CreateWriter().Write();

        foreach (var path in new[] { "/styles/", "/scripts/", "/images/", "/share/" })
        {
            Assert.DoesNotContain($"Disallow: {path}", text, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void The_sitemap_line_uses_the_configured_origin()
    {
        var writer = CreateWriter(publicOrigin: "https://example.test");

        Assert.EndsWith("\nSitemap: https://example.test/sitemap.xml\n", writer.Write(), StringComparison.Ordinal);
    }

    private static RobotsFileWriter CreateWriter(bool forceNoIndex = false, string publicOrigin = PublicOrigin)
    {
        var seoOptions = Options.Create(new SeoOptions { PublicOrigin = publicOrigin, ForceNoIndex = forceNoIndex });
        var robotsOptions = Options.Create(new RobotsOptions
        {
            DisallowedPaths = [.. DefaultDisallowedPaths],
            AllowedPaths = [.. DefaultAllowedPaths],
            RetrievalCrawlers = [.. DefaultRetrievalCrawlers],
            TrainingCrawlers = [.. DefaultTrainingCrawlers],
        });
        return new RobotsFileWriter(robotsOptions, seoOptions, new AbsoluteUrlBuilder(seoOptions));
    }
}
