namespace VirtualEconomyIndex.Web.Pages.Company.FreeData;

/// <summary>
/// A program to copy. <paramref name="Identifier"/> is its place on the page, <paramref name="NoteKey"/> the text that says how to run it,
/// <paramref name="FilePath"/> where the same text can be had as a file, which <paramref name="OpensInBrowser"/> when it is a page.
/// </summary>
public sealed record CodeExample(string Identifier, string Title, string? NoteKey, string Code, string? FilePath = null, bool OpensInBrowser = false);
