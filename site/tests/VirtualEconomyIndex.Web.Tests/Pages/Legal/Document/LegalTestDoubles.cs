using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Features.Content.FrontMatter;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;

namespace VirtualEconomyIndex.Web.Tests.Pages.Legal.Document;

/// <summary>A content service that holds documents by URL path and counts its calls.</summary>
internal sealed class FakeLegalContentDocumentService : IContentDocumentService
{
    private readonly Dictionary<string, ContentDocument> documents = new(StringComparer.Ordinal);

    public int CallCount { get; private set; }

    public void Add(ContentDocument document) => documents[document.UrlPath] = document;

    public Task<ContentDocument?> GetByUrlPathAsync(string urlPath, CancellationToken cancellationToken)
    {
        CallCount++;
        return Task.FromResult(documents.GetValueOrDefault(urlPath));
    }

    public Task<IReadOnlyList<ContentSummary>> ListAsync(ContentType contentType, int pageNumber, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ContentSummary>>([]);
}

internal sealed class FakeLegalPatternBuilder : IPagePatternBuilder
{
    public string BuildTitle(PagePatternType type, IReadOnlyDictionary<string, string> values, int pageNumber = 1) =>
        throw new NotSupportedException();

    public string FinishHandWrittenTitle(string title, int pageNumber = 1) => title + " | Virtual Economy Index";

    public string BuildDescription(PagePatternType type, IReadOnlyDictionary<string, string> values) =>
        throw new NotSupportedException();

    public string BuildHeading(PagePatternType type, IReadOnlyDictionary<string, string> values) =>
        throw new NotSupportedException();
}

internal sealed class FakeWebPageNodeBuilder : IWebPageNodeBuilder
{
    public JsonObject Build(PageMetadata metadata, string? mainEntityIdentifier = null, string? description = null, string type = "WebPage") =>
        new() { ["@type"] = type, ["name"] = metadata.Title };
}

/// <summary>An <see cref="IStringLocalizer{T}"/> that answers with the key.</summary>
internal sealed class KeyStringLocalizer<T> : IStringLocalizer<T>
{
    public LocalizedString this[string name] => new(name, name, resourceNotFound: false);

    public LocalizedString this[string name, params object[] arguments] => new(name, name, resourceNotFound: false);

    public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
}

internal static class LegalTestDocuments
{
    public const string PrivacyUrlPath = "/legal/privacy/";

    public static ContentDocument Create(string urlPath, ContentStatus status = ContentStatus.Published, string title = "Privacy Policy") =>
        new(
            new ContentFrontMatter
            {
                Title = title,
                Slug = urlPath.Trim('/').Split('/').Last(),
                Description = "What personal data the site stores.",
                Type = ContentFileType.Legal,
                Status = status,
                Game = ContentGame.All,
                Author = "editorial-team",
                Published = new DateOnly(2026, 12, 18),
                Updated = new DateOnly(2026, 12, 19),
            },
            new ContentBody([new HtmlContentSegment(new HtmlString("<p>Text.</p>"), true)], [], 1, []),
            urlPath,
            new DateTime(2026, 12, 19, 0, 0, 0, DateTimeKind.Utc));

    /// <summary>A page model whose view data can be read, as a request would give it.</summary>
    public static T WithViewData<T>(T model) where T : PageModel
    {
        var actionContext = new ActionContext(new DefaultHttpContext(), new RouteData(), new PageActionDescriptor());
        model.PageContext = new PageContext(actionContext)
        {
            ViewData = new ViewDataDictionary(new EmptyModelMetadataProvider(), new ModelStateDictionary()),
        };
        return model;
    }
}
