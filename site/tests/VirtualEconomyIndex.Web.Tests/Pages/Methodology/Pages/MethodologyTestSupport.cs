using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Html;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Features.Content.FrontMatter;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;
using VirtualEconomyIndex.Web.Hosting;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.Article;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;

namespace VirtualEconomyIndex.Web.Tests.Pages.Methodology.Pages;

/// <summary>Fakes and builders shared by the methodology page tests; the pattern builder and the localisers are the real ones.</summary>
internal static class MethodologyTestSupport
{
    public static readonly ServiceProvider Services = new ServiceCollection()
        .AddLogging()
        .AddLocalization(options => options.ResourcesPath = WebHostServiceCollectionExtensions.ResourcesPath)
        .AddSingleton<IPagePatternBuilder, PagePatternBuilder>()
        .BuildServiceProvider();

    public static IPagePatternBuilder PatternBuilder => Services.GetRequiredService<IPagePatternBuilder>();

    public static IStringLocalizer<T> Localizer<T>() => Services.GetRequiredService<IStringLocalizer<T>>();

    public static ContentDocument Document(
        string urlPath,
        string title,
        ContentStatus status = ContentStatus.Published,
        IReadOnlyList<ContentChangelogEntry>? changelog = null,
        IReadOnlyList<string>? relatedTerms = null,
        IReadOnlyList<string>? relatedTools = null,
        ContentGame game = ContentGame.Cs2,
        DateOnly? published = null,
        DateOnly? updated = null)
    {
        var frontMatter = new ContentFrontMatter
        {
            Title = title,
            Description = "How the reference price of a Counter-Strike 2 item is calculated: the median of the lowest asks across marketplaces, with the rules that remove outliers.",
            Type = ContentFileType.Methodology,
            Status = status,
            Game = game,
            Author = "editorial-team",
            Published = published ?? new DateOnly(2026, 12, 18),
            Updated = updated ?? new DateOnly(2026, 12, 19),
            Changelog = changelog ?? [],
            RelatedTerms = relatedTerms ?? [],
            RelatedTools = relatedTools ?? [],
        };
        var body = new ContentBody([new HtmlContentSegment(new HtmlString("<h2>Formula</h2><p>Text.</p>"), false)], [], 1, []);
        var modifiedOn = updated ?? new DateOnly(2026, 12, 19);
        return new ContentDocument(frontMatter, body, urlPath, modifiedOn.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
    }

    public sealed class FakeDocumentService(params ContentDocument[] documents) : IContentDocumentService
    {
        public Task<ContentDocument?> GetByUrlPathAsync(string urlPath, CancellationToken cancellationToken) =>
            Task.FromResult(documents.FirstOrDefault(document => document.UrlPath == urlPath));

        public Task<IReadOnlyList<ContentSummary>> ListAsync(ContentType contentType, int pageNumber, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<ContentSummary>>([]);
    }

    public sealed class FakeWebPageNodeBuilder : IWebPageNodeBuilder
    {
        public JsonObject Build(PageMetadata metadata, string? mainEntityIdentifier = null, string? description = null, string type = "WebPage") =>
            new() { ["@type"] = type, ["name"] = metadata.Title };
    }

    public sealed class FakeArticleNodeBuilder : IArticleNodeBuilder
    {
        public ArticleFacts? Facts { get; private set; }

        public JsonObject Build(ArticleFacts facts)
        {
            Facts = facts;
            return new JsonObject { ["@type"] = "Article", ["headline"] = facts.Headline };
        }
    }
}
