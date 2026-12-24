namespace VirtualEconomyIndex.Web.Pages.Company.FreeData;

/// <summary>A program to copy. <paramref name="Identifier"/> is its place on the page, <paramref name="NoteKey"/> the text that says how to run it.</summary>
public sealed record CodeExample(string Identifier, string Title, string? NoteKey, string Code);
