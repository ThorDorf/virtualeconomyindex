using System.Net;

namespace VirtualEconomyIndex.Web.Tests.Seo.CrawlTest;

/// <summary>The answers of a paged list to <c>?page=1</c> and to the first page number after its last page.</summary>
public sealed record PaginationProbe(
    HttpStatusCode FirstPageStatusCode,
    string? FirstPageLocation,
    int BeyondLastPageNumber,
    HttpStatusCode BeyondLastPageStatusCode);
