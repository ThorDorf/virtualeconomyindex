namespace VirtualEconomyIndex.Web.Seo.LinkModules;

/// <summary>A place in plain text that becomes a glossary link.</summary>
public sealed record GlossaryLinkMatch(int Start, int Length, string Path);
