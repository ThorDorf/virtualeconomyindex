using Microsoft.AspNetCore.Html;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.Documents;

/// <summary>A body builder that makes one paragraph segment of the Markdown text and counts its calls.</summary>
internal sealed class CountingContentBodyBuilder : IContentBodyBuilder
{
    public int CallCount { get; private set; }

    public ShortCodeContext? LastContext { get; private set; }

    public Task<ContentBody> BuildAsync(string bodyMarkdown, ShortCodeContext context, CancellationToken cancellationToken)
    {
        CallCount++;
        LastContext = context;
        ContentSegment segment = new HtmlContentSegment(new HtmlString("<p>" + bodyMarkdown.Trim() + "</p>"), IsParagraph: true);
        return Task.FromResult(new ContentBody([segment], [], 2, []));
    }
}
