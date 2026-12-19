namespace VirtualEconomyIndex.Web.Features.Content.ShortCodes;

/// <summary>Renders a Markdown body and merges the resolved short codes into it.</summary>
public interface IContentBodyBuilder
{
    Task<ContentBody> BuildAsync(string bodyMarkdown, ShortCodeContext context, CancellationToken cancellationToken);
}
