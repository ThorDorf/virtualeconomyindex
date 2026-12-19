namespace VirtualEconomyIndex.Web.Features.Content.FrontMatter;

/// <summary>A content file split into its typed front matter and its Markdown body.</summary>
public sealed record ContentFile(ContentFrontMatter FrontMatter, string BodyMarkdown);
