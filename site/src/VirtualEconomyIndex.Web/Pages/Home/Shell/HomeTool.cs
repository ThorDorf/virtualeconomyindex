namespace VirtualEconomyIndex.Web.Pages.Home.Shell;

/// <summary>A tool with the question it opens with and its current answer, or with one sentence while it has no answer.</summary>
public sealed record HomeTool(string Title, string Text, string? Answer, string? ImageKey);
