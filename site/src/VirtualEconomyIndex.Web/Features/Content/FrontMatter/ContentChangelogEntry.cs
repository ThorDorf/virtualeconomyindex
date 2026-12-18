namespace VirtualEconomyIndex.Web.Features.Content.FrontMatter;

/// <summary>One entry of the <c>changelog</c> list of a methodology file.</summary>
public sealed record ContentChangelogEntry(DateOnly Date, string Change);
