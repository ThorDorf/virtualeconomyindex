namespace VirtualEconomyIndex.Web.Seo.LinkModules;

/// <summary>A named group of links that passed the rules.</summary>
public sealed record LinkModule(string Name, IReadOnlyList<LinkModuleEntry> Entries);
