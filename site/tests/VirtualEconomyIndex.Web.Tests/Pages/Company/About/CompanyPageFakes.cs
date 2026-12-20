using VirtualEconomyIndex.Domain.Site;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Pages.Company.About;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;

namespace VirtualEconomyIndex.Web.Tests.Pages.Company.About;

/// <summary>Returns the given document for its path only.</summary>
internal sealed class FakeCompanyContentDocumentService(params ContentDocument[] documents) : IContentDocumentService
{
    public Task<ContentDocument?> GetByUrlPathAsync(string urlPath, CancellationToken cancellationToken) =>
        Task.FromResult(documents.FirstOrDefault(document => document.UrlPath == urlPath));

    public Task<IReadOnlyList<ContentSummary>> ListAsync(ContentType contentType, int pageNumber, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ContentSummary>>([]);
}

/// <summary>Returns the title unchanged, with a suffix so tests can see it was used.</summary>
internal sealed class FakeCompanyPatternBuilder : IPagePatternBuilder
{
    public string BuildTitle(PagePatternType type, IReadOnlyDictionary<string, string> values, int pageNumber = 1) =>
        throw new NotSupportedException();

    public string FinishHandWrittenTitle(string title, int pageNumber = 1) => title + " | Virtual Economy Index";

    public string BuildDescription(PagePatternType type, IReadOnlyDictionary<string, string> values) =>
        throw new NotSupportedException();

    public string BuildHeading(PagePatternType type, IReadOnlyDictionary<string, string> values) =>
        throw new NotSupportedException();
}

/// <summary>Builds a fixed WebPage node and records the metadata it was given.</summary>
internal sealed class FakeCompanyWebPageNodeBuilder : IWebPageNodeBuilder
{
    public PageMetadata? LastMetadata { get; private set; }

    public JsonObject Build(PageMetadata metadata, string? mainEntityIdentifier = null, string? description = null, string type = "WebPage")
    {
        LastMetadata = metadata;
        return new JsonObject { ["@type"] = type };
    }
}

/// <summary>Returns the key as its text, which keeps the tests independent of the resource files.</summary>
internal sealed class FakeCompanyLocalizer : IStringLocalizer<CompanyPageText>
{
    public LocalizedString this[string name] => new(name, name);

    public LocalizedString this[string name, params object[] arguments] => new(name, string.Format(System.Globalization.CultureInfo.InvariantCulture, name, arguments));

    public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
}
