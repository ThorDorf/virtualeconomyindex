using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Html;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Features.Content.FrontMatter;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;
using VirtualEconomyIndex.Web.Hosting;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.LinkModules;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;
using VirtualEconomyIndex.Web.Seo.StructuredData.DefinedTerm;

namespace VirtualEconomyIndex.Web.Tests.Pages.Glossary.Terms;

/// <summary>Fakes and builders shared by the glossary page tests; the pattern builder, link module builder and localisers are the real ones.</summary>
internal static class GlossaryTestSupport
{
    public const string ShortDefinition = "A float value is a number between 0.00 and 1.00 that shows how worn a skin is. It sets the exterior.";

    public static readonly ServiceProvider Services = new ServiceCollection()
        .AddLogging()
        .AddLocalization(options => options.ResourcesPath = WebHostServiceCollectionExtensions.ResourcesPath)
        .AddSingleton<IPagePatternBuilder, PagePatternBuilder>()
        .BuildServiceProvider();

    public static IPagePatternBuilder PatternBuilder => Services.GetRequiredService<IPagePatternBuilder>();

    public static IStringLocalizerFactory LocalizerFactory => Services.GetRequiredService<IStringLocalizerFactory>();

    public static IStringLocalizer<T> Localizer<T>() => Services.GetRequiredService<IStringLocalizer<T>>();

    public static ILinkModuleBuilder LinkModuleBuilder()
    {
        var options = Options.Create(new LinkModuleOptions
        {
            MinimumCandidates = 2,
            Maximums = new Dictionary<string, int>(StringComparer.Ordinal) { ["Glossary:RelatedTerms"] = 3, ["Glossary:AppliedPages"] = 2 },
        });
        return new LinkModuleBuilder(options, new AnchorTextRules(options), NullLogger<LinkModuleBuilder>.Instance);
    }

    public static ContentDocument Term(
        string slug,
        string term,
        ContentStatus status = ContentStatus.Published,
        IReadOnlyList<string>? relatedTerms = null,
        ContentBody? body = null)
    {
        var frontMatter = new ContentFrontMatter
        {
            Title = term,
            Slug = slug,
            Description = "A float value is a number from 0.00 to 1.00 that shows how worn a Counter-Strike 2 skin is and sets its exterior on the market.",
            Type = ContentFileType.Glossary,
            Status = status,
            Game = ContentGame.Cs2,
            Published = new DateOnly(2026, 12, 18),
            Updated = new DateOnly(2026, 12, 19),
            Term = term,
            ShortDefinition = ShortDefinition,
            RelatedTerms = relatedTerms ?? [],
        };
        return new ContentDocument(
            frontMatter,
            body ?? Body(Paragraph("Explanation text."), Heading("Example"), Paragraph("Example text.")),
            "/glossary/" + slug + "/",
            new DateTime(2026, 12, 19, 0, 0, 0, DateTimeKind.Utc));
    }

    public static ContentSummary Summary(string slug, string title, DateOnly? updatedOn = null, string? gameSlug = "cs2") =>
        new(title, title + " is a term.", "/glossary/" + slug + "/", null, gameSlug, new DateOnly(2026, 12, 18), updatedOn ?? new DateOnly(2026, 12, 19));

    public static ContentBody Body(params ContentSegment[] segments) => new(segments, [], 10, []);

    public static HtmlContentSegment Paragraph(string text) => new(new HtmlString("<p>" + text + "</p>"), true);

    public static HtmlContentSegment Heading(string text) => new(new HtmlString("<h2 id=\"" + text.ToLowerInvariant().Replace(' ', '-') + "\">" + text + "</h2>"), false);

    public sealed class FakeDocumentService(IReadOnlyList<ContentDocument> documents, IReadOnlyList<ContentSummary> summaries, int pageSize = 50) : IContentDocumentService
    {
        public int ListCalls { get; private set; }

        public Task<ContentDocument?> GetByUrlPathAsync(string urlPath, CancellationToken cancellationToken) =>
            Task.FromResult(documents.FirstOrDefault(document => document.UrlPath == urlPath && document.FrontMatter.Status == ContentStatus.Published));

        public Task<IReadOnlyList<ContentSummary>> ListAsync(ContentType contentType, int pageNumber, CancellationToken cancellationToken)
        {
            ListCalls++;
            IReadOnlyList<ContentSummary> page = contentType == ContentType.GlossaryTerm
                ? summaries.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToList()
                : [];
            return Task.FromResult(page);
        }
    }

    public sealed class FakeWebPageNodeBuilder : IWebPageNodeBuilder
    {
        public JsonObject Build(PageMetadata metadata, string? mainEntityIdentifier = null, string? description = null, string type = "WebPage") =>
            new() { ["@type"] = type, ["name"] = metadata.Title };
    }

    public sealed class FakeDefinedTermNodeBuilder : IDefinedTermNodeBuilder
    {
        public string? HubPath { get; private set; }

        public IReadOnlyList<JsonObject> Build(PageMetadata metadata, string term, string shortDefinition, string glossaryHubPath = "/glossary/")
        {
            HubPath = glossaryHubPath;
            return [new JsonObject { ["@type"] = "WebPage" }, new JsonObject { ["@type"] = "DefinedTerm", ["name"] = term, ["description"] = shortDefinition }];
        }
    }
}
