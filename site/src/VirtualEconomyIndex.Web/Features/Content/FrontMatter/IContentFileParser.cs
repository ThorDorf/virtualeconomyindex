namespace VirtualEconomyIndex.Web.Features.Content.FrontMatter;

/// <summary>Splits a content file into typed front matter and a Markdown body.</summary>
public interface IContentFileParser
{
    /// <exception cref="ContentFormatException">The front matter block is missing or a key or value is not valid.</exception>
    ContentFile Parse(string fileText);
}
