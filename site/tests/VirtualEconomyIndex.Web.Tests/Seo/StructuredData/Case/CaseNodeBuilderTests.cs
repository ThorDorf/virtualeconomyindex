using System.Text.Json.Nodes;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.StructuredData.Case;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;
using VirtualEconomyIndex.Web.Seo.StructuredData.Product;
using VirtualEconomyIndex.Web.Tests.Seo.StructuredData.Core;

namespace VirtualEconomyIndex.Web.Tests.Seo.StructuredData.Case;

public sealed class CaseNodeBuilderTests
{
    private const string CaseSlug = "kilowatt-case";
    private const string OtherSlug = "revolution-case";
    private const string CasePath = "/cs2/cases/kilowatt-case/";
    private static readonly string[] DefaultForbiddenWords = ["open", "unbox", "win", "odds", "expected value", "return"];

    private sealed class RecordingLogger : ILogger<CaseNodeBuilder>
    {
        public List<(LogLevel Level, string Message)> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            => Entries.Add((logLevel, formatter(state, exception)));
    }

    private static CaseNodeBuilder CreateBuilder(
        CaseProductMode mode = CaseProductMode.None,
        string[]? testBatchSlugs = null,
        ILogger<CaseNodeBuilder>? logger = null)
    {
        var identifiers = StructuredDataTestSupport.CreateIdentifiers();
        var absoluteUrlBuilder = new AbsoluteUrlBuilder(Options.Create(new SeoOptions { PublicOrigin = "https://virtualeconomyindex.com" }));
        var productBuilder = new ProductNodeBuilder(
            new WebPageNodeBuilder(identifiers),
            identifiers,
            absoluteUrlBuilder,
            Options.Create(new ProductMarkupOptions()));
        var options = Options.Create(new CaseStructuredDataOptions
        {
            Mode = mode,
            TestBatchSlugs = (testBatchSlugs ?? []).ToList(),
            ForbiddenWords = DefaultForbiddenWords.ToList(),
        });
        return new CaseNodeBuilder(productBuilder, options, logger ?? NullLogger<CaseNodeBuilder>.Instance);
    }

    private static PageMetadata CreateMetadata(IndexState indexState = IndexState.Indexable) => new()
    {
        Title = "Kilowatt Case Price, Contents and Expected Value (CS2)",
        CanonicalPath = CasePath,
        IndexState = indexState,
        ContentModifiedAtUtc = new DateTime(2027, 3, 14, 0, 10, 0, DateTimeKind.Utc),
    };

    private static ProductFacts CreateFacts(
        string description = "Kilowatt Case is a tradable Counter-Strike 2 container listing 17 weapon skins, priced on 12 marketplaces.",
        IReadOnlyList<KeyValuePair<string, string>>? properties = null,
        string name = "Kilowatt Case") => new(
        name,
        description,
        "/images/cs2/cases/kilowatt-case.webp",
        CasePath,
        ["Counter-Strike 2", "Containers"],
        properties ?? [],
        0.61m,
        0.88m,
        52140);

    private static bool HasProduct(IReadOnlyList<JsonObject> nodes) => nodes.Any(node => (string?)node["@type"] == "Product");

    [Fact]
    public void Mode_none_emits_only_the_web_page()
    {
        var nodes = CreateBuilder(CaseProductMode.None, [CaseSlug]).Build(CreateMetadata(), CaseSlug, CreateFacts());

        var node = Assert.Single(nodes);
        Assert.Equal("WebPage", (string?)node["@type"]);
        Assert.Null(node["mainEntity"]);
    }

    [Fact]
    public void Mode_test_batch_emits_product_for_a_slug_in_the_batch()
    {
        var nodes = CreateBuilder(CaseProductMode.TestBatch, [CaseSlug]).Build(CreateMetadata(), CaseSlug, CreateFacts());

        Assert.Equal(2, nodes.Count);
        Assert.True(HasProduct(nodes));
    }

    [Fact]
    public void Mode_test_batch_emits_only_the_web_page_for_a_slug_outside_the_batch()
    {
        var nodes = CreateBuilder(CaseProductMode.TestBatch, [OtherSlug]).Build(CreateMetadata(), CaseSlug, CreateFacts());

        Assert.Single(nodes);
        Assert.False(HasProduct(nodes));
    }

    [Fact]
    public void The_batch_comparison_is_ordinal()
    {
        var nodes = CreateBuilder(CaseProductMode.TestBatch, [CaseSlug.ToUpperInvariant()]).Build(CreateMetadata(), CaseSlug, CreateFacts());

        Assert.Single(nodes);
    }

    [Fact]
    public void Mode_all_emits_product_for_every_indexable_case()
    {
        var nodes = CreateBuilder(CaseProductMode.All).Build(CreateMetadata(), OtherSlug, CreateFacts());

        Assert.Equal(2, nodes.Count);
        Assert.True(HasProduct(nodes));
    }

    [Theory]
    [InlineData(CaseProductMode.TestBatch)]
    [InlineData(CaseProductMode.All)]
    public void A_no_index_case_emits_only_the_web_page(CaseProductMode mode)
    {
        var nodes = CreateBuilder(mode, [CaseSlug]).Build(CreateMetadata(IndexState.NoIndex), CaseSlug, CreateFacts());

        Assert.Single(nodes);
        Assert.False(HasProduct(nodes));
    }

    [Theory]
    [InlineData("Kilowatt Case is a container you can unbox for skins.")]
    [InlineData("Kilowatt Case, priced on 12 marketplaces. UNBOX it today.")]
    [InlineData("Kilowatt Case shows the odds of each skin.")]
    [InlineData("Kilowatt Case and its Expected Value.")]
    [InlineData("A tradable case you can win skins from.")]
    [InlineData("Open the Kilowatt Case.")]
    [InlineData("The return of the Kilowatt Case.")]
    public void A_forbidden_word_in_the_description_is_refused_and_logged(string description)
    {
        var logger = new RecordingLogger();
        var nodes = CreateBuilder(CaseProductMode.All, logger: logger).Build(CreateMetadata(), CaseSlug, CreateFacts(description));

        var node = Assert.Single(nodes);
        Assert.Equal("WebPage", (string?)node["@type"]);
        Assert.Null(node["mainEntity"]);
        var entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Error, entry.Level);
        Assert.Contains(CaseSlug, entry.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_forbidden_word_in_a_property_value_is_refused()
    {
        var facts = CreateFacts(properties: [new("Note", "Good odds")]);

        var nodes = CreateBuilder(CaseProductMode.All).Build(CreateMetadata(), CaseSlug, facts);

        Assert.Single(nodes);
    }

    [Fact]
    public void A_forbidden_word_in_the_name_or_a_property_name_is_allowed()
    {
        var facts = CreateFacts(name: "Operation Riptide Case: Unbox Edition", properties: [new("Odds", "None")]);

        var nodes = CreateBuilder(CaseProductMode.All).Build(CreateMetadata(), CaseSlug, facts);

        Assert.Equal(2, nodes.Count);
    }

    [Fact]
    public void A_forbidden_word_inside_a_longer_word_is_allowed()
    {
        var facts = CreateFacts("Kilowatt Case is a tradable container: an Opening-free, winter-ready, returned-to-stock listing of 17 skins.");

        var nodes = CreateBuilder(CaseProductMode.All).Build(CreateMetadata(), CaseSlug, facts);

        Assert.Equal(2, nodes.Count);
    }

    [Fact]
    public void A_refused_case_logs_nothing_when_the_mode_does_not_allow_product()
    {
        var logger = new RecordingLogger();
        var nodes = CreateBuilder(CaseProductMode.None, logger: logger).Build(CreateMetadata(), CaseSlug, CreateFacts("You can unbox it."));

        Assert.Single(nodes);
        Assert.Empty(logger.Entries);
    }

    [Fact]
    public void An_allowed_case_equals_the_case_example_of_the_playbook()
    {
        var nodes = CreateBuilder(CaseProductMode.TestBatch, [CaseSlug]).Build(CreateMetadata(), CaseSlug, CreateFacts());

        var expected = JsonNode.Parse("""
            [
              {
                "@type": "WebPage",
                "@id": "https://virtualeconomyindex.com/cs2/cases/kilowatt-case/",
                "url": "https://virtualeconomyindex.com/cs2/cases/kilowatt-case/",
                "name": "Kilowatt Case Price, Contents and Expected Value (CS2)",
                "dateModified": "2027-03-14T00:10:00Z",
                "isPartOf": { "@id": "https://virtualeconomyindex.com/#website" },
                "mainEntity": { "@id": "https://virtualeconomyindex.com/cs2/cases/kilowatt-case/#product" }
              },
              {
                "@type": "Product",
                "@id": "https://virtualeconomyindex.com/cs2/cases/kilowatt-case/#product",
                "name": "Kilowatt Case",
                "description": "Kilowatt Case is a tradable Counter-Strike 2 container listing 17 weapon skins, priced on 12 marketplaces.",
                "image": "https://virtualeconomyindex.com/images/cs2/cases/kilowatt-case.webp",
                "url": "https://virtualeconomyindex.com/cs2/cases/kilowatt-case/",
                "category": "Counter-Strike 2 > Containers",
                "offers": {
                  "@type": "AggregateOffer",
                  "priceCurrency": "USD",
                  "lowPrice": "0.61",
                  "highPrice": "0.88",
                  "offerCount": 52140
                }
              }
            ]
            """)!;

        Assert.True(JsonNode.DeepEquals(expected, new JsonArray(nodes.Select(node => (JsonNode?)node.DeepClone()).ToArray())));
        Assert.Null(nodes[1]["additionalProperty"]);
    }

    [Fact]
    public void The_default_configuration_emits_no_product()
    {
        var section = JsonNode.Parse(File.ReadAllText(ConfigurationFragmentPath()))!["StructuredData"]!["CaseProduct"]!;
        var values = new Dictionary<string, string?>
        {
            [$"{CaseStructuredDataOptions.SectionName}:Mode"] = (string?)section["Mode"],
        };
        AddList(values, "TestBatchSlugs", section["TestBatchSlugs"]!.AsArray());
        AddList(values, "ForbiddenWords", section["ForbiddenWords"]!.AsArray());

        var configuration = new ConfigurationBuilder().AddInMemoryCollection(values).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(Options.Create(new SeoOptions { PublicOrigin = "https://virtualeconomyindex.com" }));
        services.AddSingleton<IAbsoluteUrlBuilder, AbsoluteUrlBuilder>();
        services.AddStructuredDataCore(configuration);
        services.AddStructuredDataProduct(configuration);
        services.AddStructuredDataCase(configuration);
        using var provider = services.BuildServiceProvider();

        var options = provider.GetRequiredService<IOptions<CaseStructuredDataOptions>>().Value;
        Assert.Equal(CaseProductMode.None, options.Mode);
        Assert.Empty(options.TestBatchSlugs);
        Assert.Equal(DefaultForbiddenWords, options.ForbiddenWords);

        var nodes = provider.GetRequiredService<ICaseNodeBuilder>().Build(CreateMetadata(), CaseSlug, CreateFacts());
        Assert.Single(nodes);
        Assert.False(HasProduct(nodes));
    }

    [Fact]
    public void An_empty_forbidden_word_list_fails_validation()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            [$"{CaseStructuredDataOptions.SectionName}:Mode"] = "All",
        }).Build();
        var services = new ServiceCollection();
        services.AddStructuredDataCase(configuration);
        using var provider = services.BuildServiceProvider();

        Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IOptions<CaseStructuredDataOptions>>().Value);
    }

    private static void AddList(Dictionary<string, string?> values, string name, JsonArray items)
    {
        for (var index = 0; index < items.Count; index++)
        {
            values[$"{CaseStructuredDataOptions.SectionName}:{name}:{index}"] = (string?)items[index];
        }
    }

    private static string ConfigurationFragmentPath()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "src", "VirtualEconomyIndex.Web", "Configuration", "Web.SeoCaseStructuredData.json");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException("Web.SeoCaseStructuredData.json was not found above the test output folder.");
    }
}
