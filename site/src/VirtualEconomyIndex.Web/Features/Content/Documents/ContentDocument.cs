using System.ComponentModel;
using VirtualEconomyIndex.Web.Features.Content.FrontMatter;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;

namespace VirtualEconomyIndex.Web.Features.Content.Documents;

/// <summary>
/// A content file ready for a page: its front matter, its rendered body, the URL path it is served at and the instant its
/// content last changed (front matter <c>updated</c>, else <c>published</c>, else the stored update date, at 00:00 Coordinated
/// Universal Time). Immutable, so that <c>HybridCache</c> keeps the instance instead of serialising it.
/// </summary>
[ImmutableObject(true)]
public sealed record ContentDocument(ContentFrontMatter FrontMatter, ContentBody Body, string UrlPath, DateTime ModifiedAtUtc)
{
    /// <summary>The document without its body.</summary>
    public ContentOutline ToOutline() => new(FrontMatter, Body.WordCount, UrlPath, ModifiedAtUtc);
}
