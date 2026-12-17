using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;
using Microsoft.Extensions.Configuration;

namespace VirtualEconomyIndex.Web.Tests.Seo.StructuredData.Core;

public sealed class JsonLdGraphContributorTests
{
    private const string ScriptStart = "<script type=\"application/ld+json\">";

    private sealed class RecordingLogger : ILogger<JsonLdGraphContributor>
    {
        public List<(LogLevel Level, string Message)> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            => Entries.Add((logLevel, formatter(state, exception)));
    }

    private static string Render(PageMetadata metadata, ILogger<JsonLdGraphContributor>? logger = null)
    {
        var contributor = new JsonLdGraphContributor(
            new BreadcrumbListNodeBuilder(StructuredDataTestSupport.CreateIdentifiers()),
            logger ?? NullLogger<JsonLdGraphContributor>.Instance);
        var output = new HtmlContentBuilder();
        contributor.Contribute(metadata, new DefaultHttpContext(), output);
        using var writer = new StringWriter();
        output.WriteTo(writer, System.Text.Encodings.Web.HtmlEncoder.Default);
        return writer.ToString();
    }

    private static JsonObject ParseGraphDocument(string html)
    {
        var start = html.IndexOf(ScriptStart, StringComparison.Ordinal) + ScriptStart.Length;
        var end = html.IndexOf("</script>", start, StringComparison.Ordinal);
        return JsonNode.Parse(html[start..end])!.AsObject();
    }

    private static PageMetadata WithBreadcrumb() => new()
    {
        Title = "Rifles",
        CanonicalPath = "/cs2/rifles/",
        Breadcrumb = [new BreadcrumbEntry("Home", "/"), new BreadcrumbEntry("Rifles", null)],
    };

    [Fact]
    public void A_page_with_only_a_breadcrumb_emits_one_script_with_only_the_breadcrumb_list()
    {
        var html = Render(WithBreadcrumb());

        Assert.Equal(1, html.Split(ScriptStart).Length - 1);
        var document = ParseGraphDocument(html);
        Assert.Equal("https://schema.org", (string?)document["@context"]);
        var graph = document["@graph"]!.AsArray();
        Assert.Single(graph);
        Assert.Equal("BreadcrumbList", (string?)graph[0]!["@type"]);
    }

    [Fact]
    public void Page_nodes_follow_the_breadcrumb_in_the_same_graph()
    {
        var metadata = WithBreadcrumb();
        metadata.StructuredData.Add(new JsonObject { ["@type"] = "WebPage", ["name"] = "Rifles" });

        var graph = ParseGraphDocument(Render(metadata))["@graph"]!.AsArray();

        Assert.Equal(2, graph.Count);
        Assert.Equal("BreadcrumbList", (string?)graph[0]!["@type"]);
        Assert.Equal("WebPage", (string?)graph[1]!["@type"]);
    }

    [Fact]
    public void An_empty_graph_writes_nothing()
    {
        Assert.Equal(string.Empty, Render(new PageMetadata { Title = "Home", CanonicalPath = "/" }));
    }

    [Theory]
    [InlineData("FAQPage")]
    [InlineData("HowTo")]
    [InlineData("SoftwareApplication")]
    public void Forbidden_types_are_dropped_and_logged_with_the_page_path(string type)
    {
        var logger = new RecordingLogger();
        var metadata = WithBreadcrumb();
        metadata.StructuredData.Add(new JsonObject { ["@type"] = type });
        metadata.StructuredData.Add(new JsonObject { ["@type"] = "WebPage" });

        var graph = ParseGraphDocument(Render(metadata, logger))["@graph"]!.AsArray();

        Assert.DoesNotContain(graph, node => (string?)node!["@type"] == type);
        Assert.Equal(2, graph.Count);
        var entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Error, entry.Level);
        Assert.Contains("/cs2/rifles/", entry.Message);
    }

    [Fact]
    public void Forbidden_properties_are_removed_at_every_depth()
    {
        var logger = new RecordingLogger();
        var metadata = WithBreadcrumb();
        metadata.StructuredData.Add(new JsonObject
        {
            ["@type"] = "WebSite",
            ["potentialAction"] = new JsonObject { ["@type"] = "SearchAction" },
            ["name"] = "Kept",
            ["mainEntity"] = new JsonObject
            {
                ["@type"] = "Product",
                ["review"] = new JsonArray(new JsonObject { ["@type"] = "Review" }),
                ["aggregateRating"] = new JsonObject { ["ratingValue"] = 5 },
                ["offers"] = new JsonArray(new JsonObject { ["review"] = "x", ["price"] = "1.00" }),
            },
        });

        var html = Render(metadata, logger);

        Assert.DoesNotContain("potentialAction", html);
        Assert.DoesNotContain("review", html);
        Assert.DoesNotContain("aggregateRating", html);
        Assert.Contains("Kept", html);
        Assert.Contains("1.00", html);
        Assert.Single(logger.Entries);
    }

    [Fact]
    public void The_page_metadata_is_not_changed_by_the_filtering()
    {
        var metadata = WithBreadcrumb();
        var node = new JsonObject { ["@type"] = "WebSite", ["potentialAction"] = "x" };
        metadata.StructuredData.Add(node);

        Render(metadata);

        Assert.True(node.ContainsKey("potentialAction"));
    }

    [Fact]
    public void A_less_than_sign_in_a_value_is_escaped_so_the_script_cannot_be_closed()
    {
        var metadata = WithBreadcrumb();
        metadata.StructuredData.Add(new JsonObject { ["@type"] = "WebPage", ["name"] = "</script><b>" });

        var html = Render(metadata);

        Assert.Equal(1, html.Split("</script>").Length - 1);
        Assert.DoesNotContain("<b>", html);
    }

    [Fact]
    public void The_module_registers_the_contributor_and_builders()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddOptions<SeoOptions>();
        services.AddSingleton<IAbsoluteUrlBuilder, AbsoluteUrlBuilder>();
        services.AddStructuredDataCore(new ConfigurationBuilder().Build());

        using var provider = services.BuildServiceProvider();
        Assert.Contains(provider.GetServices<ISeoHeadContributor>(), contributor => contributor is JsonLdGraphContributor { Order: 300 });
        Assert.IsType<WebPageNodeBuilder>(provider.GetRequiredService<IWebPageNodeBuilder>());
    }
}
