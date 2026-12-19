using VirtualEconomyIndex.Web.Features.Content.FrontMatter;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.Validation;

/// <summary>
/// One file of a content folder. <see cref="File"/> is <c>null</c> when the file does not parse, and then
/// <see cref="ParseError"/> says why.
/// </summary>
/// <param name="RelativePath">Path from the content folder with forward slashes, for example <c>articles/example.md</c>.</param>
/// <param name="FolderName">The folder the file lies in, or an empty string when it is not directly inside one folder.</param>
/// <param name="FileName">The file name with its <c>.md</c> ending.</param>
/// <param name="Text">The file exactly as read.</param>
/// <param name="File">The parsed front matter and body, or <c>null</c>.</param>
/// <param name="ParseError">The reason the file does not parse, or <c>null</c>.</param>
internal sealed record ContentDocument(
    string RelativePath,
    string FolderName,
    string FileName,
    string Text,
    ContentFile? File,
    string? ParseError)
{
    /// <summary>The file name without its ending; by the content style guide this equals the front matter slug.</summary>
    public string Slug => Path.GetFileNameWithoutExtension(FileName);
}
